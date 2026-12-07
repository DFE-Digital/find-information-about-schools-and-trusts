using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Models;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Queries;
using DfE.FindInformationAcademiesTrusts.Data.Enums;
using DfE.FindInformationAcademiesTrusts.HttpServices;
using DfE.FindInformationAcademiesTrusts.Pages.Shared;
using DfE.FindInformationAcademiesTrusts.Pages.Shared.DataSource;
using DfE.FindInformationAcademiesTrusts.Services.DataSource;
using GovUK.Dfe.AcademiesApi.Client.Contracts;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DfE.FindInformationAcademiesTrusts.Pages.LocalAuthorities;

public class ContactsModel(IGetLocalAuthorities getLocalAuthorities, IGetEstablishmentsTemp getEstablishments, IMediator mediator)
    : BasePageModel, ILocalAuthorityAreaModel
{
    public SchoolDfeContacts Contacts { get; private set; } = new(null, null, null);
    public List<DataSourcePageListEntry> DataSourcesPerPage { get; } = [];

    public string LaName => LocalAuthority?.Name ?? string.Empty;
    string ILocalAuthorityAreaModel.LaCode => LocalAuthority?.Code ?? string.Empty;
    public string ActiveTab => "contacts";
    public int SchoolCount { get; private set; }

    [BindProperty(SupportsGet = true)] public string? LaCode { get; set; }

    public NameAndCodeDto LocalAuthority { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync()
    {
        if (string.IsNullOrWhiteSpace(LaCode)) return NotFound();

        var matches = await getLocalAuthorities.SearchLocalAuthorities(null, LaCode);
        var match = matches.FirstOrDefault(la => la.Code == LaCode) ?? matches.FirstOrDefault();
        if (match is null) return NotFound();

        LocalAuthority = match;
        SchoolCount = (await getEstablishments.GetEstablishmentsByLaCode(LaCode)).Count();

        var laCode = int.TryParse(match.Code, out var parsed) ? parsed : 0;
        Contacts = await mediator.Send(new GetSchoolDfeContactsQuery(laCode, null));
        var localAuthorityLead = Contacts.RegionsGroupLocalAuthorityLead;
        var dataSource = new DataSourceServiceModel(
            Source.FiatDb, localAuthorityLead?.LastModifiedAtTime, null, localAuthorityLead?.LastModifiedByEmail);
        DataSourcesPerPage.Add(new DataSourcePageListEntry(
            "In DfE", [new DataSourceListEntry(dataSource, "Regions group LA lead")]));

        return Page();
    }
}
