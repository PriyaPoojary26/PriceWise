import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { Product, SearchResult, SortOption } from './models';

/** The only place the app talks to the PriceWise API. */
@Injectable({ providedIn: 'root' })
export class PriceApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api`;

  search(query: string, sort: SortOption): Observable<SearchResult> {
    const params = new HttpParams().set('q', query).set('sort', sort);
    return this.http.get<SearchResult>(`${this.baseUrl}/search`, { params });
  }

  getProduct(id: string): Observable<Product> {
    return this.http.get<Product>(`${this.baseUrl}/products/${encodeURIComponent(id)}`);
  }

  getStores(): Observable<string[]> {
    return this.http.get<string[]>(`${this.baseUrl}/stores`);
  }
}

/** Turns an HTTP failure into a sentence a shopper can act on. */
export function describeError(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return 'Something went wrong. Please try again.';
  }
  switch (error.status) {
    case 0:
      return "Can't reach the PriceWise server. It may be waking up (the free server sleeps when idle), so please try again in a minute.";
    case 400: {
      const errors = error.error?.errors as Record<string, string[]> | undefined;
      const first = errors ? Object.values(errors).flat()[0] : undefined;
      return first ?? 'That search looks invalid. Please try different words.';
    }
    case 404:
      return 'We couldn’t find that product.';
    case 429:
      return 'Too many searches in a short time. Please wait a minute and try again.';
    default:
      return 'The server had a problem. Please try again in a moment.';
  }
}
