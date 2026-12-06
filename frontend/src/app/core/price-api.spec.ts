import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environments/environment';
import { PriceApi, describeError } from './price-api';

describe('PriceApi', () => {
  let api: PriceApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(PriceApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends the search text and sort order as query parameters', () => {
    api.search('iphone 15', 'PriceLowToHigh').subscribe();

    const request = http.expectOne((r) => r.url === `${environment.apiUrl}/api/search`);
    expect(request.request.params.get('q')).toBe('iphone 15');
    expect(request.request.params.get('sort')).toBe('PriceLowToHigh');
    request.flush({ query: 'iphone 15', products: [], sources: [], fetchedAt: '', fromCache: false });
  });

  it('escapes the product id in the URL', () => {
    api.getProduct('a/b').subscribe();
    http.expectOne(`${environment.apiUrl}/api/products/a%2Fb`).flush({});
  });
});

describe('describeError', () => {
  const error = (status: number, body: unknown = null) => new HttpErrorResponse({ status, error: body });

  it('explains common failures in plain words', () => {
    expect(describeError(error(0))).toContain("Can't reach");
    expect(describeError(error(404))).toContain('couldn’t find');
    expect(describeError(error(429))).toContain('Too many searches');
    expect(describeError(error(500))).toContain('server had a problem');
  });

  it('shows the API validation message for a bad request', () => {
    const body = { errors: { q: ['Search text must be between 2 and 100 characters.'] } };
    expect(describeError(error(400, body))).toBe('Search text must be between 2 and 100 characters.');
  });
});
