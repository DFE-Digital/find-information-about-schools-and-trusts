import homePage from '../../../pages/homePage';
import localAuthoritiesPage from '../../../pages/local-authorities/localAuthoritiesPage';

describe('User navigated to the LA homepage and performs searches', () => {
  beforeEach(() => {
    cy.visit("/");
    homePage
      .verifyTrustAndSchoolTabIsDefault()
      .verifyHeading('Find information about trusts and schools')
      .clickLocalAuthoritiesTab();
  });

  describe('Local authority search', () => {
    const localAuthorityName = 'Leeds';
    const localAuthorityCode = '383';

    it('returns a matching local authority when searching by name', () => {
      localAuthoritiesPage
        .assertSearchInputVisible()
        .searchFor(localAuthorityName)
        .assertSearchResultsContain(localAuthorityName);
    });

    it('returns matching local authorities when searching by partial name', () => {
      localAuthoritiesPage
        .searchFor('Lee')
        .assertSearchResultsContain(localAuthorityName);
    });

    it('returns matching results regardless of search text casing', () => {
      localAuthoritiesPage
        .searchFor('lEeDs')
        .assertSearchResultsContain(localAuthorityName);
    });

    it('returns the matching local authority when searching by LA code', () => {
      localAuthoritiesPage
        .searchFor(localAuthorityCode)
        .assertSearchResultsContain(localAuthorityName);
    });

    it('displays a no-results message for an unknown local authority', () => {
      localAuthoritiesPage
        .assertNoResultsMessageVisible('nonla12345');
    });

    it('displays sorry page on sql injection ', () => {
      localAuthoritiesPage
        .searchForSqlInjection('\'\' OR \'1\'=\'1');
    });
  });

  it('navigates between school details and pupil numbers without URL fragments', () => {
    cy.visit('/localauthorities/schools?laCode=383');

    cy.get('.govuk-tabs__tab').contains('Pupil numbers').click();
    cy.url().should('include', '/localauthorities/pupil-numbers?laCode=383');
    cy.location('hash').should('be.empty');
    cy.get('.govuk-tabs__list-item--selected').should('contain.text', 'Pupil numbers');

    cy.get('.govuk-tabs__tab').contains('Details').click();
    cy.url().should('include', '/localauthorities/schools?laCode=383');
    cy.location('hash').should('be.empty');
    cy.get('.govuk-tabs__list-item--selected').should('contain.text', 'Details');
  });

  it('uses local authority search and the current page in the breadcrumb', () => {
    cy.visit('/localauthorities/schools?laCode=383');
    cy.get('[data-testid="breadcrumb-home-link"] a')
      .should('have.text', 'Home')
      .and('have.attr', 'href', '/localauthorities/search');
    cy.get('[data-testid="breadcrumb-page-name"]').should('have.text', 'Schools');

    cy.visit('/localauthorities/contacts?laCode=383');
    cy.get('[data-testid="breadcrumb-home-link"] a')
      .should('have.text', 'Home')
      .and('have.attr', 'href', '/localauthorities/search');
    cy.get('[data-testid="breadcrumb-page-name"]').should('have.text', 'Contacts');
  });
});
