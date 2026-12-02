using System.Globalization;
using DfE.FindInformationAcademiesTrusts.Data;
using DfE.FindInformationAcademiesTrusts.Data.Repositories.Academy;
using DfE.FindInformationAcademiesTrusts.Data.Repositories.Ofsted;
using DfE.FindInformationAcademiesTrusts.Data.Repositories.PipelineAcademy;
using DfE.FindInformationAcademiesTrusts.Data.Repositories.PupilCensus;
using DfE.FindInformationAcademiesTrusts.HttpServices;
using DfE.FindInformationAcademiesTrusts.Services.Ofsted;
using DfE.FindInformationAcademiesTrusts.Services.Trust;

namespace DfE.FindInformationAcademiesTrusts.Services.Academy;

public interface IAcademyService
{
    Task<AcademyDetailsServiceModel[]> GetAcademiesInTrustDetailsAsync(string uid);
    Task<Dictionary<int, string?>> GetRuralOrUrbanByUrnsAsync(IReadOnlyCollection<int> urns);
    Task<SchoolOfstedServiceModel[]> GetAcademiesInTrustOfstedAsync(string trustReferenceNumber);
    Task<AcademyPupilNumbersServiceModel[]> GetAcademiesInTrustPupilNumbersAsync(string referenceNumber);
    Task<AcademyFreeSchoolMealsServiceModel[]> GetAcademiesInTrustFreeSchoolMealsAsync(string referenceNumber);
    Task<AcademyPipelineSummaryServiceModel> GetAcademiesPipelineSummaryAsync(string trustReferenceNumber);
    Task<AcademyPipelineServiceModel[]> GetAcademiesPipelinePreAdvisoryAsync(string trustReferenceNumber);
    Task<AcademyPipelineServiceModel[]> GetAcademiesPipelinePostAdvisoryAsync(string trustReferenceNumber);
    Task<AcademyPipelineServiceModel[]> GetAcademiesPipelineFreeSchoolsAsync(string trustReferenceNumber);
}

public class AcademyService(
    IAcademyRepository academyRepository,
    IPipelineEstablishmentRepository pipelineEstablishmentRepository,
    ITrustPupilService trustPupilService,
    IFreeSchoolMealsAverageProvider freeSchoolMealsAverageProvider,
    IOfstedHelperService ofstedHelperService): IAcademyService
{

    public async Task<AcademyDetailsServiceModel[]> GetAcademiesInTrustDetailsAsync(string uid)
    {
        var academies = await academyRepository.GetAcademiesInTrustDetailsAsync(uid);

        return academies.Select(a =>
            new AcademyDetailsServiceModel(a.Urn, a.EstablishmentName, a.LocalAuthority, a.TypeOfEstablishment,
                a.UrbanRural?.Replace("(England/Wales) ", ""), a.DateAcademyJoinedTrust)).ToArray();
    }

    public async Task<Dictionary<int, string?>> GetRuralOrUrbanByUrnsAsync(IReadOnlyCollection<int> urns)
    {
        var result = await academyRepository.GetUrbanRuralByUrnsAsync(urns);
        return result.ToDictionary(r => r.Key, r => r.Value?.Replace("(England/Wales) ", ""));
    }

    public async Task<SchoolOfstedServiceModel[]> GetAcademiesInTrustOfstedAsync(string trustReferenceNumber)
    {
        var academyOfsteds = await ofstedHelperService.GetAcademiesOfstedAsync(trustReferenceNumber);

        return academyOfsteds.Select(a =>
            new SchoolOfstedServiceModel(a.Urn, a.EstablishmentName, a.DateEstablishmentJoinedGroup, a.ShortInspection,
                a.PreviousOfstedRating, a.CurrentOfstedRating, a.IsFurtherEducationalEstablishment)).ToArray();
    }

    public async Task<AcademyPupilNumbersServiceModel[]> GetAcademiesInTrustPupilNumbersAsync(string referenceNumber)
    {
        var academies = await academyRepository.GetAcademiesInTrustPupilNumbersByTrnAsync(referenceNumber);
        var pupilNumbers = await trustPupilService.GetPupilCountsForSchoolsInTrustAsync(referenceNumber);

        return academies.Select(a =>
            new AcademyPupilNumbersServiceModel(a.Urn, a.EstablishmentName, a.PhaseOfEducation, a.AgeRange,
                GetNumberOfPupils(a), a.SchoolCapacity)).ToArray();

        Statistic<int> GetNumberOfPupils(AcademyPupilNumbers p)
        {
            if (!int.TryParse(p.Urn, out var urn)) return Statistic<int>.NotAvailable;

            return pupilNumbers.TryGetValue(urn, out var value) ? value : Statistic<int>.NotAvailable;
        }
    }

    public async Task<AcademyFreeSchoolMealsServiceModel[]> GetAcademiesInTrustFreeSchoolMealsAsync(string referenceNumber)
    {
        var academies = await academyRepository.GetAcademiesInTrustFreeSchoolMealsAsync(referenceNumber);

        return academies.Select(a =>
                new AcademyFreeSchoolMealsServiceModel(
                    a.Urn,
                    a.EstablishmentName,
                    a.PercentageFreeSchoolMeals,
                    a.LocalAuthorityCode.HasValue ?
                    freeSchoolMealsAverageProvider.GetLaAverage(a.LocalAuthorityCode.Value, a.PhaseOfEducation,
                        a.TypeOfEstablishment) : 0.00,
                    freeSchoolMealsAverageProvider.GetNationalAverage(a.PhaseOfEducation, a.TypeOfEstablishment)))
            .ToArray();
    }

    public async Task<AcademyPipelineSummaryServiceModel> GetAcademiesPipelineSummaryAsync(string trustReferenceNumber)
    {
        var repoSummary = await pipelineEstablishmentRepository.GetAcademiesPipelineSummaryAsync(trustReferenceNumber);

        return new AcademyPipelineSummaryServiceModel(
            repoSummary.PreAdvisoryCount,
            repoSummary.PostAdvisoryCount,
            repoSummary.FreeSchoolsCount
        );
    }

    public async Task<AcademyPipelineServiceModel[]> GetAcademiesPipelinePreAdvisoryAsync(string trustReferenceNumber)
    {
        var advisoryConversions =
            await pipelineEstablishmentRepository.GetAdvisoryConversionEstablishmentsAsync(trustReferenceNumber,
                AdvisoryType.PreAdvisory);

        var advisoryTransfers =
            await pipelineEstablishmentRepository.GetAdvisoryTransferEstablishmentsAsync(trustReferenceNumber,
                AdvisoryType.PreAdvisory);

        var preAdvisoryEstablishments = advisoryConversions.Concat(advisoryTransfers);

        return preAdvisoryEstablishments.Select(fs => new AcademyPipelineServiceModel(
            fs.Urn,
            fs.EstablishmentName,
            fs.AgeRange,
            fs.LocalAuthority,
            fs.ProjectType,
            fs.ChangeDate
        )).ToArray();
    }

    public async Task<AcademyPipelineServiceModel[]> GetAcademiesPipelinePostAdvisoryAsync(string trustReferenceNumber)
    {
        var advisoryConversions =
            await pipelineEstablishmentRepository.GetAdvisoryConversionEstablishmentsAsync(trustReferenceNumber,
                AdvisoryType.PostAdvisory);

        var advisoryTransfers =
            await pipelineEstablishmentRepository.GetAdvisoryTransferEstablishmentsAsync(trustReferenceNumber,
                AdvisoryType.PostAdvisory);

        var postAdvisoryEstablishments = advisoryConversions.Concat(advisoryTransfers);

        return postAdvisoryEstablishments.Select(fs => new AcademyPipelineServiceModel(
            fs.Urn,
            fs.EstablishmentName,
            fs.AgeRange,
            fs.LocalAuthority,
            fs.ProjectType,
            fs.ChangeDate
        )).ToArray();
    }

    public async Task<AcademyPipelineServiceModel[]> GetAcademiesPipelineFreeSchoolsAsync(string trustReferenceNumber)
    {
        var freeSchools =
            await pipelineEstablishmentRepository.GetPipelineFreeSchoolProjectsAsync(trustReferenceNumber);

        return freeSchools.Select(fs => new AcademyPipelineServiceModel(
            fs.Urn,
            fs.EstablishmentName,
            fs.AgeRange,
            fs.LocalAuthority,
            fs.ProjectType,
            fs.ChangeDate
        )).ToArray();
    }
}
