using DfE.FindInformationAcademiesTrusts.Data.Enums;
using DfE.FindInformationAcademiesTrusts.HttpServices;
using DfE.FindInformationAcademiesTrusts.Pages.LocalAuthorities;
using DfE.FindInformationAcademiesTrusts.Pages.Shared.DataSource;
using DfE.FindInformationAcademiesTrusts.Services.Academy;
using GovUK.Dfe.AcademiesApi.Client.Contracts;
using EstablishmentDto = GovUK.Dfe.CoreLibs.Contracts.Academies.V4.Establishments.EstablishmentDto;
using V4NameAndCodeDto = GovUK.Dfe.CoreLibs.Contracts.Academies.V4.Establishments.NameAndCodeDto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DfE.FindInformationAcademiesTrusts.UnitTests.Pages.LocalAuthorities;

public class SchoolsModelTests
{
    private readonly IGetLocalAuthorities _mockGetLocalAuthorities = Substitute.For<IGetLocalAuthorities>();
    private readonly IGetEstablishmentsTemp _mockGetEstablishments = Substitute.For<IGetEstablishmentsTemp>();
    private readonly IAcademyService _mockAcademyService = Substitute.For<IAcademyService>();
    private static readonly int[] ExpectedUrns = [1, 2];
    private readonly SchoolsModel _sut;

    public SchoolsModelTests()
    {
        _mockGetEstablishments.GetEstablishmentsByLaCode(Arg.Any<string>()).Returns([]);
        _mockAcademyService.GetRuralOrUrbanByUrnsAsync(Arg.Any<IReadOnlyCollection<int>>())
            .Returns(new Dictionary<int, string?>());

        _sut = new SchoolsModel(_mockGetLocalAuthorities, _mockGetEstablishments,
            Mocks.MockDataSourceService.CreateSubstitute(), _mockAcademyService);
    }

    private void SetUpAuthority(string code = "383")
    {
        _sut.LaCode = code;
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, code)
            .Returns(new List<NameAndCodeDto> { new() { Code = code, Name = "Leeds" } });
    }

    [Fact]
    public async Task OnGetAsync_maps_establishments_to_schools_ordered_by_name()
    {
        SetUpAuthority();
        _mockGetEstablishments.GetEstablishmentsByLaCode("383").Returns([
            new EstablishmentDto
            {
                Urn = "2", Name = "Zeta school", EstablishmentType = new V4NameAndCodeDto { Name = "Community school" },
                PhaseOfEducation = new V4NameAndCodeDto { Name = "Primary" }, StatutoryLowAge = "4",
                StatutoryHighAge = "11", SchoolCapacity = "200", NoOfBoys = "80", NoOfGirls = "70"
            },
            new EstablishmentDto { Urn = "1", Name = "Alpha school" }
        ]);
        _mockAcademyService.GetRuralOrUrbanByUrnsAsync(Arg.Any<IReadOnlyCollection<int>>())
            .Returns(new Dictionary<int, string?> { [2] = "Urban city and town" });

        await _sut.OnGetAsync();

        _sut.Schools.Select(s => s.Name).Should().Equal("Alpha school", "Zeta school");
        _sut.Schools[1].Should().Be(new LocalAuthoritySchool(2, "Zeta school", "Community school",
            "Urban city and town", "Primary", "4 to 11", 200, 150));
    }

    [Fact]
    public async Task OnGetAsync_gets_rural_or_urban_for_the_urns_of_the_schools()
    {
        SetUpAuthority();
        _mockGetEstablishments.GetEstablishmentsByLaCode("383").Returns([
            new EstablishmentDto { Urn = "1", Name = "A" },
            new EstablishmentDto { Urn = "2", Name = "B" }
        ]);

        await _sut.OnGetAsync();

        await _mockAcademyService.Received(1)
            .GetRuralOrUrbanByUrnsAsync(Arg.Is<IReadOnlyCollection<int>>(u => u.OrderBy(x => x).SequenceEqual(ExpectedUrns)));
    }

    [Fact]
    public async Task OnGetAsync_sets_pupils_to_null_when_no_boys_or_girls_numbers()
    {
        SetUpAuthority();
        _mockGetEstablishments.GetEstablishmentsByLaCode("383")
            .Returns([new EstablishmentDto { Urn = "1", Name = "A", SchoolCapacity = "100" }]);

        await _sut.OnGetAsync();

        _sut.Schools[0].Pupils.Should().BeNull();
        _sut.Schools[0].PercentFull.Should().BeNull();
    }

    [Fact]
    public async Task OnGetAsync_sets_correct_data_source_list()
    {
        SetUpAuthority();

        await _sut.OnGetAsync();

        _sut.DataSourcesPerPage.Should().BeEquivalentTo([
            new DataSourcePageListEntry("Local authority details",
                [new DataSourceListEntry(Mocks.MockDataSourceService.Gias)]),
            new DataSourcePageListEntry("Local authority summary",
                [new DataSourceListEntry(Mocks.MockDataSourceService.Gias)]),
            new DataSourcePageListEntry("Reference numbers",
                [new DataSourceListEntry(Mocks.MockDataSourceService.Gias)])
        ], options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task OnGetAsync_sets_area_model_values()
    {
        SetUpAuthority();

        await _sut.OnGetAsync();

        _sut.LaName.Should().Be("Leeds");
        ((ILocalAuthorityAreaModel)_sut).LaCode.Should().Be("383");
        _sut.ActiveTab.Should().Be("schools");
    }

    [Theory]
    [InlineData(150, 200, 75)]
    [InlineData(100, 300, 33)]
    [InlineData(250, 200, 125)]
    public void LocalAuthoritySchool_PercentFull_is_rounded_pupils_over_capacity(int pupils, int capacity,
        int expected)
    {
        var school = new LocalAuthoritySchool(1, "A", null, null, null, "", capacity, pupils);

        school.PercentFull.Should().Be(expected);
    }

    [Theory]
    [InlineData(100, 0)]
    [InlineData(100, null)]
    [InlineData(null, 100)]
    public void LocalAuthoritySchool_PercentFull_is_null_without_pupils_or_capacity(int? pupils, int? capacity)
    {
        var school = new LocalAuthoritySchool(1, "A", null, null, null, "", capacity, pupils);

        school.PercentFull.Should().BeNull();
    }

    [Fact]
    public void LaCode_property_is_null_by_default()
    {
        _sut.LaCode.Should().BeNull();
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
    }

    [Fact]
    public async Task OnGetAsync_should_return_not_found_when_no_matching_authority()
    {
        _sut.LaCode = "383";
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, "383")
            .Returns(new List<NameAndCodeDto>());

        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<NotFoundResult>();
        await _mockGetLocalAuthorities.Received(1).SearchLocalAuthorities(null, "383");
    }

    [Fact]
    public async Task OnGetAsync_should_return_page_with_matching_authority()
    {
        var expectedAuthority = new NameAndCodeDto { Code = "383", Name = "Leeds" };
        _sut.LaCode = "383";
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, "383")
            .Returns(new List<NameAndCodeDto> { expectedAuthority });

        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<PageResult>();
        _sut.LocalAuthority.Should().BeSameAs(expectedAuthority);
        await _mockGetLocalAuthorities.Received(1).SearchLocalAuthorities(null, "383");
    }

    [Fact]
    public async Task OnGetAsync_should_prefer_exact_code_match_over_first_result()
    {
        var expectedAuthority = new NameAndCodeDto { Code = "383", Name = "Leeds" };
        _sut.LaCode = "383";
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, "383")
            .Returns(new List<NameAndCodeDto>
            {
                new() { Code = "380", Name = "Bradford" },
                expectedAuthority
            });

        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<PageResult>();
        _sut.LocalAuthority.Should().BeSameAs(expectedAuthority);
    }

    [Fact]
    public async Task OnGetAsync_should_return_first_result_when_no_exact_code_match()
    {
        var firstAuthority = new NameAndCodeDto { Code = "380", Name = "Bradford" };
        _sut.LaCode = "38";
        _mockGetLocalAuthorities.SearchLocalAuthorities(null, "38")
            .Returns(new List<NameAndCodeDto>
            {
                firstAuthority,
                new() { Code = "383", Name = "Leeds" }
            });

        var result = await _sut.OnGetAsync();

        result.Should().BeOfType<PageResult>();
        _sut.LocalAuthority.Should().BeSameAs(firstAuthority);
    }
}
