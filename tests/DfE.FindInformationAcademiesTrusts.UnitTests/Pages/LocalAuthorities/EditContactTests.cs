using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Commands;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Models;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Queries;
using DfE.FindInformationAcademiesTrusts.Domain.Entities;
using DfE.FindInformationAcademiesTrusts.Domain.Enums;
using DfE.FindInformationAcademiesTrusts.HttpServices;
using DfE.FindInformationAcademiesTrusts.Pages.LocalAuthorities;
using GovUK.Dfe.AcademiesApi.Client.Contracts;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DfE.FindInformationAcademiesTrusts.UnitTests.Pages.LocalAuthorities;

public class EditContactModelTests
{
    private const int LaCode = 383;

    private readonly EditContactModel _sut;
    private readonly IGetEstablishmentsTemp _mockGetEstablishments = Substitute.For<IGetEstablishmentsTemp>();
    private readonly IMediator _mockMediator = Substitute.For<IMediator>();
    private readonly IGetLocalAuthorities _mockGetLocalAuthorities = Substitute.For<IGetLocalAuthorities>();
    private readonly NameAndCodeDto _authority = new() { Code = LaCode.ToString(), Name = "Leeds" };

    public EditContactModelTests()
    {
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, LaCode.ToString())
            .Returns(new List<NameAndCodeDto> { _authority });

        _sut = new EditContactModel(_mockGetLocalAuthorities, _mockGetEstablishments, _mockMediator)
        {
            LaCode = LaCode.ToString(), Name = "New Name", Email = "new.name@education.gov.uk"
        };
    }

    [Fact]
    public async Task OnGetAsync_loads_the_contact_for_the_role()
    {
        _mockMediator.Send(new GetSchoolContactQuery(LaCode, SchoolContactRole.RegionsGroupLocalAuthorityLead))
            .Returns(new SchoolContact
            {
                LaCode = LaCode, Role = SchoolContactRole.RegionsGroupLocalAuthorityLead, Name = "Existing Name",
                Email = "existing@education.gov.uk"
            });

        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<PageResult>();
        _sut.Name.Should().Be("Existing Name");
        _sut.Email.Should().Be("existing@education.gov.uk");
        _sut.LocalAuthority.Should().BeSameAs(_authority);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task OnGetAsync_returns_not_found_when_no_la_code_given(string? laCode)
    {
        _sut.LaCode = laCode;

        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<NotFoundResult>();
        await _mockGetLocalAuthorities.DidNotReceiveWithAnyArgs().SearchLocalAuthorities(default, default);
    }

    [Fact]
    public async Task OnGetAsync_returns_not_found_when_local_authority_does_not_exist()
    {
        _sut.LaCode = "999";
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, "999").Returns(new List<NameAndCodeDto>());

        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<NotFoundResult>();
    }

    [Theory]
    [InlineData(true, true, "Changes made to the Regions group local authority lead name and email were updated.")]
    [InlineData(true, false, "Changes made to the Regions group local authority lead name were updated.")]
    [InlineData(false, true, "Changes made to the Regions group local authority lead email were updated.")]
    [InlineData(false, false, "")]
    public async Task OnPostAsync_updates_contact_and_redirects(bool nameUpdated, bool emailUpdated,
        string expectedMessage)
    {
        _mockMediator.Send(new UpdateSchoolContactCommand(LaCode, SchoolContactRole.RegionsGroupLocalAuthorityLead,
                "New Name", "new.name@education.gov.uk"))
            .Returns(new ContactUpdated(nameUpdated, emailUpdated));

        var result = await _sut.OnPostAsync();

        await _mockMediator.Received(1).Send(new UpdateSchoolContactCommand(LaCode,
            SchoolContactRole.RegionsGroupLocalAuthorityLead, "New Name", "new.name@education.gov.uk"));
        _sut.ContactUpdatedMessage.Should().Be(expectedMessage);
        var redirect = result.Should().BeOfType<RedirectToPageResult>().Subject;
        redirect.PageName.Should().Be("/LocalAuthorities/Contacts");
        redirect.RouteValues!["LaCode"].Should().Be(LaCode.ToString());
    }

    [Fact]
    public async Task OnPostAsync_returns_page_without_updating_when_model_is_invalid()
    {
        _sut.ModelState.AddModelError("Email", "Invalid");

        var result = await _sut.OnPostAsync();

        result.Should().BeOfType<PageResult>();
        await _mockMediator.DidNotReceive().Send(Arg.Any<UpdateSchoolContactCommand>());
    }

    [Fact]
    public async Task OnPostAsync_returns_not_found_when_local_authority_does_not_exist()
    {
        _sut.LaCode = "999";
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, "999").Returns(new List<NameAndCodeDto>());

        var result = await _sut.OnPostAsync();

        result.Should().BeOfType<NotFoundResult>();
        await _mockMediator.DidNotReceive().Send(Arg.Any<UpdateSchoolContactCommand>());
    }

    [Fact]
    public async Task OnGetAsync_sets_area_model_values()
    {
        await _sut.OnGetAsync();

        _sut.LaName.Should().Be("Leeds");
        ((ILocalAuthorityAreaModel)_sut).LaCode.Should().Be(LaCode.ToString());
        _sut.ActiveTab.Should().Be("contacts");
        EditContactModel.RoleName.Should().Be("Regions group local authority lead");
    }
}
