using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Models;
using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Queries;
using DfE.FindInformationAcademiesTrusts.Data.Enums;
using DfE.FindInformationAcademiesTrusts.Domain.Entities;
using DfE.FindInformationAcademiesTrusts.Domain.Enums;
using DfE.FindInformationAcademiesTrusts.HttpServices;
using DfE.FindInformationAcademiesTrusts.Pages.LocalAuthorities;
using DfE.FindInformationAcademiesTrusts.Pages.Shared.DataSource;
using DfE.FindInformationAcademiesTrusts.Services.DataSource;
using GovUK.Dfe.AcademiesApi.Client.Contracts;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DfE.FindInformationAcademiesTrusts.UnitTests.Pages.LocalAuthorities;

public class ContactsModelTests
{
    private readonly IGetLocalAuthorities _mockGetLocalAuthorities = Substitute.For<IGetLocalAuthorities>();
    private readonly IGetEstablishmentsTemp _mockGetEstablishments = Substitute.For<IGetEstablishmentsTemp>();
    private readonly IMediator _mockMediator = Substitute.For<IMediator>();
    private readonly ContactsModel _sut;
    private const int LaCode = 383;

    private static readonly DateTime LastModified = new(2025, 6, 1);
    private const string LastModifiedBy = "editor@education.gov.uk";

    private readonly SchoolDfeContacts _contacts = new(
        new SchoolContact
        {
            LaCode = LaCode, Role = SchoolContactRole.RegionsGroupLocalAuthorityLead, Name = "Regions Lead",
            Email = "rgl@education.gov.uk", LastModifiedAtTime = LastModified, LastModifiedByEmail = LastModifiedBy
        },
        null,
        null);

    private readonly NameAndCodeDto _authority = new() { Code = LaCode.ToString(), Name = "Leeds" };

    public ContactsModelTests()
    {
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, LaCode.ToString())
            .Returns(new List<NameAndCodeDto> { _authority });
        _mockMediator.Send(Arg.Any<GetSchoolDfeContactsQuery>()).Returns(_contacts);

        _sut = new ContactsModel(_mockGetLocalAuthorities, _mockGetEstablishments, _mockMediator) { LaCode = LaCode.ToString() };
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task OnGetAsync_should_return_not_found_if_no_la_code_given(string? laCode)
    {
        _sut.LaCode = laCode;

        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<NotFoundResult>();
        await _mockGetLocalAuthorities.DidNotReceiveWithAnyArgs().SearchLocalAuthorities(default, default);
        await _mockMediator.DidNotReceiveWithAnyArgs().Send(Arg.Any<GetSchoolDfeContactsQuery>());
    }

    [Fact]
    public async Task OnGetAsync_should_return_not_found_when_no_matching_authority()
    {
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, LaCode.ToString())
            .Returns(new List<NameAndCodeDto>());

        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<NotFoundResult>();
        await _mockMediator.DidNotReceiveWithAnyArgs().Send(Arg.Any<GetSchoolDfeContactsQuery>());
    }

    [Fact]
    public async Task OnGetAsync_should_return_page_with_matching_authority()
    {
        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<PageResult>();
        _sut.LocalAuthority.Should().BeSameAs(_authority);
    }

    [Fact]
    public async Task OnGetAsync_should_prefer_exact_code_match_over_first_result()
    {
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, LaCode.ToString())
            .Returns(new List<NameAndCodeDto>
            {
                new() { Code = "380", Name = "Bradford" },
                _authority
            });

        await _sut.OnGetAsync();

        _sut.LocalAuthority.Should().BeSameAs(_authority);
    }

    [Fact]
    public async Task OnGetAsync_should_return_first_result_when_no_exact_code_match()
    {
        var firstAuthority = new NameAndCodeDto { Code = "380", Name = "Bradford" };
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, LaCode.ToString())
            .Returns(new List<NameAndCodeDto> { firstAuthority, new() { Code = "381", Name = "Calderdale" } });

        await _sut.OnGetAsync();

        _sut.LocalAuthority.Should().BeSameAs(firstAuthority);
    }

    [Fact]
    public async Task OnGetAsync_sets_dfe_contacts()
    {
        await _sut.OnGetAsync();

        _sut.Contacts.Should().Be(_contacts);
    }

    [Fact]
    public async Task OnGetAsync_sets_data_source_for_dfe_contact()
    {
        await _sut.OnGetAsync();

        _sut.DataSourcesPerPage.Should().BeEquivalentTo([
            new DataSourcePageListEntry("In DfE", [
                new DataSourceListEntry(
                    new DataSourceServiceModel(Source.FiatDb, LastModified, null, LastModifiedBy),
                    "Regions group LA lead")
            ])
        ]);
    }

    [Fact]
    public async Task OnGetAsync_queries_contacts_for_la_code_without_trust_uid()
    {
        await _sut.OnGetAsync();

        await _mockMediator.Received(1).Send(new GetSchoolDfeContactsQuery(LaCode, null));
    }

    [Fact]
    public async Task OnGetAsync_queries_with_la_code_zero_when_code_is_not_numeric()
    {
        var nonNumeric = new NameAndCodeDto { Code = "abc", Name = "Unknown" };
        _sut.LaCode = "abc";
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, "abc")
            .Returns(new List<NameAndCodeDto> { nonNumeric });

        await _sut.OnGetAsync();

        await _mockMediator.Received(1).Send(new GetSchoolDfeContactsQuery(0, null));
    }

    [Fact]
    public async Task OnGetAsync_sets_area_model_values()
    {
        await _sut.OnGetAsync();

        _sut.LaName.Should().Be("Leeds");
        ((ILocalAuthorityAreaModel)_sut).LaCode.Should().Be(LaCode.ToString());
        _sut.ActiveTab.Should().Be("contacts");
    }
}
