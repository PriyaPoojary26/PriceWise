import { Component, computed, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { SORT_OPTIONS, SearchResult, SortOption, isSortOption } from '../core/models';
import { PriceApi, describeError } from '../core/price-api';
import { ProductCard } from '../shared/product-card';

type SearchState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'done'; result: SearchResult };

/** /search?q=...&sort=...: the URL is the source of truth, so results can be shared and bookmarked. */
@Component({
  selector: 'app-search-page',
  imports: [ProductCard],
  template: `
    @let s = state();
    <div class="results-header">
      <h1 class="results-title">
        @if (query()) {
          <span class="muted results-for">Results for</span> <mark class="query-mark">{{ query() }}</mark>
        } @else {
          Search
        }
      </h1>
      <label class="sort">
        <span class="small muted">Sort by</span>
        <select [value]="sort()" (change)="changeSort($event)">
          @for (option of sortOptions; track option.value) {
            <option [value]="option.value">{{ option.label }}</option>
          }
        </select>
      </label>
    </div>

    @switch (s.status) {
      @case ('idle') {
        <p class="muted">Type a product name above to compare prices.</p>
      }
      @case ('loading') {
        <p class="muted" role="status">Checking every store…</p>
        <p class="muted slow-hint">Still working: the free server may be waking up, which can take up to a minute.</p>
        @for (i of [1, 2, 3]; track i) {
          <div class="card skeleton" aria-hidden="true"></div>
        }
      }
      @case ('error') {
        <div class="card notice error" role="alert">{{ s.message }}</div>
      }
      @case ('done') {
        <div class="sources" aria-label="Stores checked">
          @for (source of s.result.sources; track source.store) {
            <span class="source" [class.failed]="!source.succeeded"
              [title]="source.succeeded ? source.elapsedMs + ' ms' : (source.error ?? 'Failed')">
              {{ source.succeeded ? '✓' : '✕' }} {{ source.store }}
              @if (source.succeeded) {
                <span class="muted">({{ source.offerCount }})</span>
              } @else {
                <span>· {{ source.error ?? 'unavailable' }}</span>
              }
            </span>
          }
          @if (s.result.fromCache) {
            <span class="source muted" title="Served from cache, refreshed every hour">⚡ cached</span>
          }
        </div>

        @if (s.result.isDemo) {
          <div class="card notice demo" role="note">
            <strong>Demo data.</strong> Live prices aren’t available right now, so these results are simulated and
            prices are illustrative. Try again later for live prices.
          </div>
        }

        @if (s.result.products.length) {
          <p class="muted small" role="status">
            {{ s.result.products.length }} {{ s.result.products.length === 1 ? 'product' : 'products' }} found
          </p>
          @let products = s.result.products;
          <div class="product-list">
            @for (product of products; track product.id; let first = $first) {
              @if (first && spotlight()) {
                <app-product-card [product]="product" [query]="query()" [featured]="true" />
                @if (products.length > 1) {
                  <h2 class="list-heading">Other matches</h2>
                }
              } @else {
                <app-product-card [product]="product" [query]="query()" />
              }
            }
          </div>
        } @else {
          <div class="card notice" role="status">
            <p><strong>We couldn’t find prices for “{{ query() }}” right now.</strong></p>
            @if (anySourceFailed(s.result)) {
              <p class="muted">Some price sources didn’t respond, so results may be missing. Please try again in a few minutes.</p>
            } @else {
              <p class="muted">The stores we check don’t list a price for this search at the moment. You could try:</p>
              <ul class="muted tips">
                <li>checking the spelling of the product name</li>
                <li>searching for the brand and model only, such as “realme T200x” or “Galaxy S24”</li>
                <li>removing extra words such as colour or size</li>
              </ul>
            }
          </div>
        }
      }
    }
  `,
})
export class SearchPage {
  private readonly api = inject(PriceApi);
  private readonly router = inject(Router);

  // Bound from the URL's query parameters (withComponentInputBinding).
  readonly q = input<string>();
  readonly sortParam = input<string>(undefined, { alias: 'sort' });

  protected readonly sortOptions = SORT_OPTIONS;
  protected readonly query = computed(() => (this.q() ?? '').trim());
  protected readonly sort = computed<SortOption>(() => {
    const value = this.sortParam();
    return isSortOption(value) ? value : 'Relevance';
  });

  /** The top result is spotlighted as the best match only when sorted by relevance; a price sort has no "match". */
  protected readonly spotlight = computed(() => this.sort() === 'Relevance');

  private readonly request = computed(() => ({ query: this.query(), sort: this.sort() }));

  protected readonly state = toSignal(
    toObservable(this.request).pipe(
      // switchMap cancels the previous request when the user searches again before it finishes.
      switchMap(({ query, sort }) =>
        query.length < 2
          ? of<SearchState>({ status: 'idle' })
          : this.api.search(query, sort).pipe(
              map((result): SearchState => ({ status: 'done', result })),
              catchError((error) => of<SearchState>({ status: 'error', message: describeError(error) })),
              startWith<SearchState>({ status: 'loading' }),
            ),
      ),
    ),
    { initialValue: { status: 'loading' } as SearchState },
  );

  protected anySourceFailed(result: SearchResult): boolean {
    return result.sources.some((s) => !s.succeeded);
  }

  protected changeSort(event: Event): void {
    const sort = (event.target as HTMLSelectElement).value;
    this.router.navigate([], {
      queryParams: { sort: sort === 'Relevance' ? null : sort },
      queryParamsHandling: 'merge',
    });
  }
}
