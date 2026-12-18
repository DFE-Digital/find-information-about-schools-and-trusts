using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Commands;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Queries;
using DfE.FindInformationAcademiesTrusts.Domain.Enums;
using DfE.FindInformationAcademiesTrusts.Extensions;
using DfE.FindInformationAcademiesTrusts.Services.DataSource;
using DfE.FindInformationAcademiesTrusts.Services.Trust;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DfE.FindInformationAcademiesTrusts.Pages.Trusts.Contacts;

public class DeleteModel(IMediator mediator, IDataSourceService dataSourceService, ITrustService trustService)
    : TrustsAreaModel(dataSourceService, trustService)
{
    [BindProperty(SupportsGet = true)] public string? Region { get; set; }

    public string? Name { get; set; }
    public string? Email { get; set; }
    
    [BindProperty]
    public string? TrustRegulationLeadDefault { get; set; }
    
    [TempData] public string ContactDeletedHeader { get; set; } = string.Empty;
    [TempData] public string ContactDeletedMessage { get; set; } = string.Empty;
    
    public override async Task<IActionResult> OnGetAsync()
    {
        var pageResult = await base.OnGetAsync();
        if (pageResult is NotFoundResult) return pageResult;

        Region = TrustSummary.Region;
        TrustRegulationLeadDefault = GetDefaultRegulationLeadContact(Region);
        
        var contact = await mediator.Send(new GetTrustContactQuery(int.Parse(Uid), TrustContactRole.TrustRegulationLead));
        Name = contact?.Name;
        Email = contact?.Email;
        
        return pageResult;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var pageResult = await base.OnGetAsync();
        if (pageResult is NotFoundResult) return pageResult;
        
        Region = TrustSummary.Region;
        TrustRegulationLeadDefault = GetDefaultRegulationLeadContact(Region);
        
        var existingContact = await mediator.Send(new GetTrustContactQuery(int.Parse(Uid), TrustContactRole.TrustRegulationLead));
        Name = existingContact?.Name;
        Email = existingContact?.Email;
        
        await mediator.Send(new DeleteTrustContactCommand(int.Parse(Uid)));
        
        ContactDeletedHeader = "Trust regulation lead deleted";
        ContactDeletedMessage = $"{Name} has been removed as the trust regulation lead. The new contact is {TrustRegulationLeadDefault}";

        return RedirectToPage("/Trusts/Contacts/InDfe", new { Uid, ReferenceNumber });
    }

    private static string GetDefaultRegulationLeadContact(string? region)
    {
        var trustRegion = ViewConstants.TrustRegulationLeadContacts.Keys
            .FirstOrDefault(key => string.Equals(key, region, StringComparison.OrdinalIgnoreCase)) ?? region;

        return ViewConstants.TrustRegulationLeadContacts.TryGetValue(trustRegion ?? string.Empty, out var defaultContact)
            ? defaultContact
            : string.Empty;
    }
}