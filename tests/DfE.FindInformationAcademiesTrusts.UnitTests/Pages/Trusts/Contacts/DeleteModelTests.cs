using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Commands;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Models;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Queries;
using DfE.FindInformationAcademiesTrusts.Domain.Entities;
using DfE.FindInformationAcademiesTrusts.Domain.Enums;
using DfE.FindInformationAcademiesTrusts.Pages.Trusts.Contacts;
using DfE.FindInformationAcademiesTrusts.Services.DataSource;
using DfE.FindInformationAcademiesTrusts.Services.Trust;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DfE.FindInformationAcademiesTrusts.UnitTests.Pages.Trusts.Contacts;

public class DeleteModelTests
{
    private readonly DeleteModel _sut;
    private readonly IMediator _mockMediator = Substitute.For<IMediator>();
    private readonly ITrustService _mockTrustService = Substitute.For<ITrustService>();

    public DeleteModelTests()
    {
        _mockTrustService.GetTrustSummaryAsync("TR1234")
            .Returns(new TrustSummaryServiceModel("1234", "TR1234", "My Trust", "Multi-academy trust", 3, "Yorkshire and the Humber"));

        _sut = new DeleteModel(_mockMediator, Substitute.For<IDataSourceService>(), _mockTrustService)
        {
            Uid = "1234",
            ReferenceNumber = "TR1234"
        };
    }

    [Fact]
    public async Task OnPostAsync_deletes_trust_regulation_lead_and_sets_success_banner_message()
    {
        _mockMediator.Send(new GetTrustContactQuery(1234, TrustContactRole.TrustRegulationLead))
            .Returns(new TrustContact
                { Uid = 1234, Role = TrustContactRole.TrustRegulationLead, Name = "Jane Doe", Email = "jane.doe@education.gov.uk" });
        _mockMediator.Send(new DeleteTrustContactCommand(1234))
            .Returns(new ContactUpdated(false, false));

        var result = await _sut.OnPostAsync();

        var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.PageName.Should().Be("/Trusts/Contacts/InDfe");
        redirect.RouteValues!["Uid"].Should().Be("1234");
        redirect.RouteValues!["ReferenceNumber"].Should().Be("TR1234");
        _sut.ContactDeletedHeader.Should().Be("Trust regulation lead deleted");
        _sut.ContactDeletedMessage.Should().Be(
            "Jane Doe has been removed as the trust regulation lead. The new contact is RG.YH@education.gov.uk");
    }

    [Fact]
    public async Task OnPostAsync_returns_not_found_when_trust_does_not_exist()
    {
        _sut.ReferenceNumber = "TR9999";

        var result = await _sut.OnPostAsync();

        result.Should().BeOfType<NotFoundResult>();
        await _mockMediator.DidNotReceive().Send(Arg.Any<DeleteTrustContactCommand>());
    }
}
