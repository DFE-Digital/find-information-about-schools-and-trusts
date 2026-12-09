using DfE.FindInformationAcademiesTrusts.Data.Enums;
using DfE.FindInformationAcademiesTrusts.HttpServices;
using DfE.FindInformationAcademiesTrusts.Pages.Shared;
using DfE.FindInformationAcademiesTrusts.Pages.Shared.DataSource;
using DfE.FindInformationAcademiesTrusts.Services.DataSource;
using DfE.FindInformationAcademiesTrusts.Services.Academy;
using GovUK.Dfe.AcademiesApi.Client.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace DfE.FindInformationAcademiesTrusts.Pages.LocalAuthorities;

public record LocalAuthoritySchool(
    int Urn,
    string Name,
    string? Type,
    string? RuralOrUrban,
    string? Phase,
    string AgeRange,
    int? Capacity,
    int? Pupils)
{
    public decimal? PercentFull => Pupils is not null && Capacity is > 0
        ? Math.Round((decimal)Pupils.Value / Capacity.Value * 100)
        : null;
}

public class SchoolsModel(
    IGetLocalAuthorities getLocalAuthorities,
    IGetEstablishmentsTemp getEstablishments,
    IDataSourceService dataSourceService,
    IAcademyService academyService)
    : BasePageModel, ILocalAuthorityAreaModel
{
    public List<DataSourcePageListEntry> DataSourcesPerPage { get; } = [];

    public string LaName => LocalAuthority?.Name ?? string.Empty;
    string ILocalAuthorityAreaModel.LaCode => LocalAuthority?.Code ?? string.Empty;
    public string ActiveTab => "schools";
    int ILocalAuthorityAreaModel.SchoolCount => Schools.Count;

    public IReadOnlyList<LocalAuthoritySchool> Schools { get; private set; } = [];

    [BindProperty(SupportsGet = true)] public string? LaCode { get; set; }

    public NameAndCodeDto LocalAuthority { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync()
    {
        if (string.IsNullOrWhiteSpace(LaCode)) return NotFound();

        var matches = await getLocalAuthorities.SearchLocalAuthorities(null, LaCode);
        var match = matches.FirstOrDefault(la => la.Code == LaCode) ?? matches.FirstOrDefault();
        if (match is null) return NotFound();

        LocalAuthority = match;

        var establishments = await getEstablishments.GetEstablishmentsByLaCode(LaCode);
        var urns = establishments.Select(e => int.TryParse(e.Urn, out var u) ? u : 0).ToList();
        var ruralOrUrban = await academyService.GetRuralOrUrbanByUrnsAsync(urns);
        Schools = establishments
            .OrderBy(e => e.Name)
            .Select(e => new LocalAuthoritySchool(
                int.TryParse(e.Urn, out var urn) ? urn : 0,
                e.Name,
                e.EstablishmentType?.Name,
                ruralOrUrban.GetValueOrDefault(int.TryParse(e.Urn, out var u) ? u : 0),
                e.PhaseOfEducation?.Name,
                $"{e.StatutoryLowAge} to {e.StatutoryHighAge}",
                int.TryParse(e.SchoolCapacity, out var capacity) ? capacity : null,
                SumPupils(e.NoOfBoys?.ToString(), e.NoOfGirls?.ToString())))
            .ToList();
        var giasDataSource = await dataSourceService.GetAsync(Source.Gias);
        DataSourcesPerPage.AddRange(
        [
            new DataSourcePageListEntry("Local authority details", [new DataSourceListEntry(giasDataSource)]),
            new DataSourcePageListEntry("Local authority summary", [new DataSourceListEntry(giasDataSource)]),
            new DataSourcePageListEntry("Reference numbers", [new DataSourceListEntry(giasDataSource)])
        ]);

        return Page();
    }

    private static int? SumPupils(string? boys, string? girls)
    {
        var hasBoys = int.TryParse(boys, out var b);
        var hasGirls = int.TryParse(girls, out var g);
        return hasBoys || hasGirls ? b + g : null;
    }
}
