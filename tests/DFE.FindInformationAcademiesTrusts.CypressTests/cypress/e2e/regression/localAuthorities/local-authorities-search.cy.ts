import homePage from '../../../pages/homePage';
import localAuthoritiesPage from '../../../pages/local-authorities/localAuthoritiesPage';

describe('User navigated to the Local authorities page and performs searches', () => {
  beforeEach(() => {
    cy.visit("/");
    homePage
      .verifyTrustAndSchoolTabIsDefault()
      .verifyHeading('Find information about trusts and schools')
      .clickLocalAuthoritiesTab();
  });

  it('returns a matching local authority when searching by name', () => {
    localAuthoritiesPage
      .assertSearchInputVisible()
      .searchFor('Leeds')
      .assertSearchResultsContain('Leeds');
  });

  it('returns matching local authorities when searching by partial name', () => {
    localAuthoritiesPage
      .searchFor('Lee')
      .assertSearchResultsContain('Leeds');
  });

  it('returns matching results regardless of search text casing', () => {
    localAuthoritiesPage
      .searchFor('lEeds')
      .assertSearchResultsContain('Leeds');
  });

  it('returns the matching local authority when searching by LA code', () => {
    localAuthoritiesPage
      .searchFor('383')
      .assertSearchResultsContain('Leeds');
  });

  it('displays a no-results message for an unknown local authority', () => {
    localAuthoritiesPage
      .assertNoResultsMessageVisible('nonla12345');
  });

  it('displays sorry page on sql injection ', () => {
    localAuthoritiesPage
      .searchForSqlInjection('\'\' OR \'1\'=\'1');
  });

  it('navigates to school details tab and records should have data', () => {
    localAuthoritiesPage
      .searchFor('Leeds')
      .schoolsTheLaSupportsTabOpens()
      .detailsTabOpensByDefault()
      .displaySchoolRecordsWithDetails()
      .clickFirstSchoolRecord()
      .navigatesToSchoolDetailsPage()

  });

  it('navigates to the Pupil numbers tab and records should have data', () => {
    localAuthoritiesPage
      .searchFor('Leeds')
      .navigateToPupilNumbers()
      .displayPupilNumbersRecordsWithDetails()
      .clickFirstPupilNumbersRecord()
      .navigatesToSchoolDetailsPage()
  });

  it('uses local authority search and the current page in the breadcrumb', () => {
    localAuthoritiesPage
      .searchFor('Manchester')
      .correctBreadcrumbDisplays('Manchester');
  });

  it('navigate to the Contacts tab', () => {
    localAuthoritiesPage
      .searchFor('Leeds')
      .navigatetoContactsTab()
      .displayInDfeContactDetails()
      .whereThisInformationCameFrom()
      .changeRegionalGroupLALeadContact()
  });
});
