using System.ComponentModel.DataAnnotations;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Commands;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Queries;
using DfE.FindInformationAcademiesTrusts.Domain.Enums;
using DfE.FindInformationAcademiesTrusts.Extensions;
using DfE.FindInformationAcademiesTrusts.HttpServices;
using DfE.FindInformationAcademiesTrusts.Pages.Shared;
using DfE.FindInformationAcademiesTrusts.Validation;
using Dfe.FindInformationAcademiesTrusts.Models;
using GovUK.Dfe.AcademiesApi.Client.Contracts;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DfE.FindInformationAcademiesTrusts.Pages.LocalAuthorities;

public class EditContactModel(IGetLocalAuthorities getLocalAuthorities, IGetEstablishmentsTemp getEstablishments, IMediator mediator)
    : BasePageModel, ILocalAuthorityAreaModel
{
    private const SchoolContactRole Role = SchoolContactRole.RegionsGroupLocalAuthorityLead;

    [BindProperty(SupportsGet = true)] public string? LaCode { get; set; }

    [BindProperty]
    [BindRequired]
    [MaxLength(500)]
    public string? Name { get; set; }

    [BindProperty]
    [BindRequired]
    [DfeEmailAddress]
    [MaxLength(320)]
    public string? Email { get; set; }

    [TempData] public string ContactUpdatedMessage { get; set; } = string.Empty;

    public NameAndCodeDto LocalAuthority { get; private set; } = null!;

    public static string RoleName => Role.MapRoleToViewString();
    public string LaName => LocalAuthority?.Name ?? string.Empty;
    string ILocalAuthorityAreaModel.LaCode => LocalAuthority?.Code ?? string.Empty;
    public string ActiveTab => "contacts";
    public int SchoolCount { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await LoadLocalAuthorityAsync()) return NotFound();

        var contact = await mediator.Send(new GetSchoolContactQuery(ParsedLaCode, Role));
        Name = contact?.Name;
        Email = contact?.Email;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!await LoadLocalAuthorityAsync()) return NotFound();
        if (!ModelState.IsValid) return Page();

        var result = await mediator.Send(new UpdateSchoolContactCommand(ParsedLaCode, Role, Name, Email));
        ContactUpdatedMessage = result.ToMessage(RoleName);

        return RedirectToPage(Links.LocalAuthorities.LocalAuthorityContacts.Page, new { LaCode = LocalAuthority.Code });
    }

    private int ParsedLaCode => int.TryParse(LocalAuthority.Code, out var code) ? code : 0;

    private async Task<bool> LoadLocalAuthorityAsync()
    {
        if (string.IsNullOrWhiteSpace(LaCode)) return false;

        var matches = await getLocalAuthorities.SearchLocalAuthorities(null, LaCode);
        var match = matches.FirstOrDefault(la => la.Code == LaCode) ?? matches.FirstOrDefault();
        if (match is null) return false;

        LocalAuthority = match;
        SchoolCount = (await getEstablishments.GetEstablishmentsByLaCode(LaCode)).Count();
        return true;
    }
}
