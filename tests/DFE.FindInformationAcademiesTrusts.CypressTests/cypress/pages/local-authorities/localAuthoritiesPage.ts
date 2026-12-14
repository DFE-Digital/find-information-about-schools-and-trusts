import { AutocompleteHelper } from '../../support/autocompleteHelper';

class LocalAuthoritiesPage {

    elements = {
        laSearchBox: () => cy.get('#la-search'),
        mainLaSearchButton: () => cy.get('[data-testid="search"]'),
        laSearchAutoComplete: () => cy.get('#la-search-autocomplete-container'),
        autoCompleteFirstOption: () => cy.get('#la-search__option--0'),
        searchInput: () => cy.get('input[placeholder="e.g. leeds"]')
    };

    public localAuthoritiesPageAppears(): this {
        cy.get('h1').should('contain.text', 'Find information about local authorities');

        return this;
    }

    public enterMainSearchText(searchText: string): this {
        AutocompleteHelper.typeWithAutocomplete(this.elements.laSearchBox, searchText);

        return this;
    }

    public checkSearchInstructionsAndInput(): this {
        cy.contains('Search for a local authority').should('be.visible');

        cy.get('.govuk-hint').contains('Search by LA Code or name. Include any punctuation in names.')
            .should('be.visible');

        cy.get('#la-search-autocomplete-container')
            .should('be.visible');

        return this;
    }

    public assertPageHeading(expectedHeading: string): this {
        cy.get('h1').should('contain.text', expectedHeading);

        return this;
    }

    public assertSearchInputVisible(): this {
        this.elements.laSearchBox().should('be.visible');
        this.elements.searchInput().should('be.visible');
        cy.get('[data-testid="search"]')
            .should('be.visible')
            .and('be.enabled');

        return this;
    }

    public assertOtherToolsAndProductsCardsVisible(): this {
        const toolNames = [
            /Local Authority Interactive Tool\s+\(LAIT\)/,
            /Attainment Tool with Latest Available Schools Time-series\s+\(ATLAST\)/,
            /Explore Education Statistics\s+\(EES\)/,
            /Financial Benchmarking and Insights Tool\s+\(FBIT\)/,
            /Association of Directors of Children’s Services\s+\(ADCS\)/,
            /Data tools/,
        ];

        toolNames.forEach((name) => {
            cy.contains('a', name)
                .should('be.visible')
                .and('have.attr', 'target', '_blank');
        });

        return this;
    }

    public searchFor(value: string): this {
        this.elements.laSearchBox().clear().type(value);
        this.elements.laSearchAutoComplete().should('be.visible');
        this.elements.autoCompleteFirstOption().should('be.visible').click();
        this.elements.mainLaSearchButton().click();
        cy.url().should('include', '/localauthorities/schools');

        return this;
    }

    public assertSearchResultsContain(value: string): this {
        cy.contains('a, td, th, li, span, div', value, { matchCase: false }).should('be.visible');
        return this;
    }

    public assertNoResultsMessageVisible(value: string): this {
        this.elements.laSearchBox().clear().type(value);
        this.elements.mainLaSearchButton().click();
        cy.url().should('include', '/localauthorities/results');
        cy.get('h1').should('contain.text', 'Search');
        cy.get('#results-details')
            .invoke('text')
            .should('include', `No results for "${value}"`);

        return this;
    }

    public searchForSqlInjection(value: string): this {
        this.elements.laSearchBox().clear().type(value);
        this.elements.mainLaSearchButton().click();
        cy.get('h1').should('contain.text', 'Sorry, there is a problem with the service');

        return this;
    }

    public schoolsTheLaSupportsTabOpens(): this {
        cy.get('.govuk-service-navigation__active-fallback').should('be.visible');
        cy.get('h2').should('contain.text', 'LA maintained schools');
        cy.url().should('include', '/localauthorities/schools');

        return this;
    }

    public detailsTabOpensByDefault(): this {
        cy.get('h2').should('contain.text', 'LA maintained schools');
        cy.get('#la-details-caption').should('be.visible');
       
        return this;
    }

    public displaySchoolRecordsWithDetails(): this {
        cy.get('.govuk-tabs__tab').first().should('be.visible').click();
        cy.get('#la-details-caption').should('be.visible')
            .closest('table').within(() => {
                cy.get('thead th').should(($headers) => {
                    const headers = $headers.toArray().map((header) =>
                        (header.textContent ?? '').replace(/\s+/g, ' ').trim()
                    );
                    expect(headers).to.deep.equal(['School name', 'URN', 'Type', 'Rural or urban']);
                });
                cy.get('tbody tr').should('have.length.greaterThan', 0);
                cy.get('tbody tr').first().find('th, td').should('have.length.greaterThan', 0).each(($cell) => {
                    expect($cell.text().trim()).not.to.be.empty;
                });
            });

        return this;
    }

    public navigateToPupilNumbers(): this {
        cy.get('.govuk-tabs__tab').eq(1).contains('Pupil numbers').click();
        cy.get('#la-pupils-caption').should('be.visible');

        return this;
    }

    public displayPupilNumbersRecordsWithDetails(): this {
        cy.get('#la-pupils-caption').should('be.visible')
            .closest('table').within(() => {
                cy.get('thead th').should(($headers) => {
                    const headers = $headers.toArray().map((header) =>
                        (header.textContent ?? '').replace(/\s+/g, ' ').trim()
                    );
                    expect(headers).to.deep.equal([
                        'School name',
                        'URN',
                        'Phase and age range',
                        'Pupil numbers',
                        'Pupil capacity',
                        '% full'
                    ]);
                });
                cy.get('tbody tr').should('have.length.greaterThan', 0);
                cy.get('tbody tr').first().find('th, td').should('have.length', 6).each(($cell) => {
                    expect($cell.text().trim()).not.to.be.empty;
                });
            });

        return this;
    }

    public clickFirstSchoolRecord(): this {
        cy.get('#la-details-caption')
            .closest('table')
            .find('tbody tr')
            .first()
            .find('th a, td a')
            .first()
            .click();
        return this;
    }

    public correctBreadcrumbDisplays(la: string): this {
        cy.get('[data-testid="breadcrumb-home-link"] a')
            .should('have.text', 'Home')
            .and('have.attr', 'href', '/localauthorities/search');
        cy.get('.govuk-breadcrumbs__list-item').should('have.length', 3);
        cy.get('.govuk-breadcrumbs__list-item').eq(1)
            .invoke('text')
            .then((text) => {
                expect(text.trim()).to.equal(la);
            });

        cy.get('[data-testid="breadcrumb-page-name"]')
            .should('have.text', 'Schools');

        return this;
    }

    public navigatetoContactsTab(): this {
        cy.get('[data-testid="la-contacts-tab"]').click();
        cy.get('h2').should('contain', 'Contacts');

        return this;
    }

    public displayInDfeContactDetails(): this {
        cy.get('[data-testid="contacts-in-dfe-tab"]').should('be.visible');
        cy.get('.govuk-summary-card').should('contain', 'Regions group local authority lead');

        return this;
    }

    public changeRegionalGroupLALeadContact(): this {
        cy.get('a').contains('Change').should('be.visible').click();
        cy.get('h2').should('contain', 'Edit Regions group local authority lead details');

        return this;
    }

    public whereThisInformationCameFrom(): this {
        cy.get('[data-testid="data-source-and-updates"]').should('be.visible').click();
        cy.get('[data-testid="data-source-more-info-link"]').should('be.visible');

        return this;
    }

    public clickFirstPupilNumbersRecord(): this {
        cy.get('[data-testid="school-row"]')
            .closest('table')
            .find('tbody tr')
            .first()
            .find('th a, td a')
            .first()
            .click();

        return this;
    }

    public navigatesToSchoolDetailsPage(): this {
        cy.url().should('include', '/schools/overview/details');
        return this;
    }
}

const localAuthoritiesPage = new LocalAuthoritiesPage();
export default localAuthoritiesPage;
