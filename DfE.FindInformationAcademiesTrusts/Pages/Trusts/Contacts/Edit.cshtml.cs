using System.ComponentModel.DataAnnotations;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Commands;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Queries;
using DfE.FindInformationAcademiesTrusts.Domain.Enums;
using DfE.FindInformationAcademiesTrusts.Extensions;
using DfE.FindInformationAcademiesTrusts.Pages.Shared;
using DfE.FindInformationAcademiesTrusts.Services.DataSource;
using DfE.FindInformationAcademiesTrusts.Services.Trust;
using DfE.FindInformationAcademiesTrusts.Validation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DfE.FindInformationAcademiesTrusts.Pages.Trusts.Contacts;

public class EditModel(IMediator mediator, IDataSourceService dataSourceService, ITrustService trustService)
    : TrustsAreaModel(dataSourceService, trustService)
{
    [BindProperty(SupportsGet = true)] public TrustContactRole Role { get; set; }
    
    [BindProperty(SupportsGet = true)] public string? Region { get; set; }

    [BindProperty]
    [BindRequired]
    [MaxLength(500)]
    public string? Name { get; set; }

    [BindProperty]
    [BindRequired]
    [DfeEmailAddress]
    [MaxLength(320)]
    public string? Email { get; set; }

    public string RoleName => Role.MapRoleToViewString();

    [TempData] public string ContactUpdatedMessage { get; set; } = string.Empty;

    public override PageMetadata PageMetadata =>
        base.PageMetadata with { PageName = InDfeModel.PageName, SubPageName = $"Edit {RoleName} details" };

    public override async Task<IActionResult> OnGetAsync()
    {
        if (!Enum.IsDefined(Role)) return NotFound();

        var pageResult = await base.OnGetAsync();
        if (pageResult is NotFoundResult) return pageResult;

        var region = ViewConstants.TrustRegulationLeadContacts.Keys
            .FirstOrDefault(key => string.Equals(key, Region, StringComparison.OrdinalIgnoreCase)) ?? Region;

        var trustRegulationLeadDefault = ViewConstants.TrustRegulationLeadContacts.TryGetValue(region ?? string.Empty, out var defaultContact)
            ? defaultContact
            : string.Empty;
        
        var contact = await mediator.Send(new GetTrustContactQuery(int.Parse(Uid), Role));
        Name = contact?.Name ?? $"{region} Directorate Support Team (default)";
        Email = contact?.Email ?? trustRegulationLeadDefault;
        


        return pageResult;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Enum.IsDefined(Role)) return NotFound();

        if (!ModelState.IsValid)
        {
            return await base.OnGetAsync();
        }

        var result = await mediator.Send(new UpdateTrustContactCommand(int.Parse(Uid), Role, Name, Email));

        ContactUpdatedMessage = result.ToMessage(RoleName);

        return RedirectToPage("/Trusts/Contacts/InDfe", new { Uid, ReferenceNumber });
    }
}
