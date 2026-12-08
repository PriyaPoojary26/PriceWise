import { Component, computed, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { PriceApi, describeError } from '../core/price-api';
import { Offer, Product, describeProduct, offerLinkText } from '../core/models';
import { InrPipe } from '../shared/inr.pipe';
import { ProductThumb } from '../shared/product-thumb';
import { Highlight } from '../shared/highlight';

type ProductState =
  | { status: 'loading' }
  | { status: 'error'; message: string; notFound: boolean }
  | { status: 'done'; product: Product };

/** /product/:id: every store's offer for one product in a comparison table. */
@Component({
  selector: 'app-product-page',
  imports: [RouterLink, InrPipe, ProductThumb, Highlight],
  template: `
    @let s = state();
    @switch (s.status) {
      @case ('loading') {
        <p class="muted" role="status">Loading product…</p>
        <div class="card skeleton tall" aria-hidden="true"></div>
      }
      @case ('error') {
        <div class="card notice" [class.error]="!s.notFound" role="alert">
          <p>{{ s.message }}</p>
          @if (s.notFound) {
            <p class="muted small">
              Product details are kept for a while after a search. Search again to refresh them.
            </p>
          }
          <a class="button secondary" routerLink="/">Back to search</a>
        </div>
      }
      @case ('done') {
        @let p = s.product;
        <nav class="small">
          <a [routerLink]="['/search']" [queryParams]="{ q: q() || p.title }">
            ← Back to results@if (q()) { for <mark>{{ q() }}</mark> }
          </a>
        </nav>

        <header class="product-header">
          <app-product-thumb [product]="p" [large]="true" />
          <div>
            @if (subtitle(p)) {
              <p class="eyebrow">{{ subtitle(p) }}</p>
            }
            <h1><app-highlight [text]="p.title" [query]="q()" /></h1>
            @if (p.averageRating) {
              <p class="muted">★ {{ p.averageRating }} average rating across {{ p.offers.length }} offers</p>
            }
          </div>
        </header>

        @if (p.bestOffer; as best) {
          <section class="card best-deal" aria-label="Best deal">
            <div>
              <p class="muted small">Best deal</p>
              <p class="best-price">{{ best.price | inr }}</p>
              <p>at <strong>{{ best.store }}</strong>@if (best.delivery) { · {{ best.delivery }} }</p>
            </div>
            <div class="best-deal-side">
              @if (p.savings) {
                <p class="savings">You save {{ p.savings | inr }} vs. the most expensive store</p>
              }
              <a class="button" [href]="best.url" target="_blank" rel="noopener noreferrer">
                {{ linkText(best, 'Go to') }} ↗
              </a>
            </div>
          </section>
        }

        <section aria-labelledby="compare-heading">
          <h2 id="compare-heading">Compare all stores</h2>
          <div class="table-wrap">
            <table class="compare">
              <thead>
                <tr>
                  <th scope="col">Store</th>
                  <th scope="col">Price</th>
                  <th scope="col">MRP</th>
                  <th scope="col">Discount</th>
                  <th scope="col">Rating</th>
                  <th scope="col">Delivery</th>
                  <th scope="col"><span class="visually-hidden">Link</span></th>
                </tr>
              </thead>
              <tbody>
                @for (offer of offersByPrice(); track $index) {
                  @let best = isBest(offer, p);
                  <tr [class.best]="best">
                    <th scope="row">
                      {{ offer.store }}
                      @if (best) {
                        <span class="badge">Lowest</span>
                      }
                    </th>
                    <td class="price">
                      {{ offer.price | inr }}
                      <span class="bar" aria-hidden="true">
                        <span [style.width.%]="barWidth(offer.price)"></span>
                      </span>
                    </td>
                    <td class="muted strike">{{ offer.mrp | inr }}</td>
                    <td>{{ offer.discountPercent ? offer.discountPercent + '% off' : '—' }}</td>
                    <td>
                      @if (offer.rating) {
                        ★ {{ offer.rating }}
                        <span class="muted small">({{ offer.reviewCount?.toLocaleString('en-IN') }})</span>
                      } @else {
                        —
                      }
                    </td>
                    <td>
                      @if (offer.inStock) {
                        {{ offer.delivery ?? 'Available' }}
                      } @else {
                        <span class="out">Out of stock</span>
                      }
                    </td>
                    <td>
                      <a [href]="offer.url" target="_blank" rel="noopener noreferrer"
                        [attr.aria-label]="linkText(offer, 'View on') + ' (opens in a new tab)'">View ↗</a>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <p class="muted small">Each store lists it as: </p>
          <ul class="muted small titles">
            @for (offer of p.offers; track $index) {
              <li><strong>{{ offer.store }}:</strong> <app-highlight [text]="offer.title" [query]="q()" /></li>
            }
          </ul>
        </section>
      }
    }
  `,
})
export class ProductPage {
  private readonly api = inject(PriceApi);

  readonly id = input.required<string>();
  /** The search that led here (?q=...), so its words stay highlighted and "Back" returns to it. */
  readonly q = input<string>();

  protected readonly state = toSignal(
    toObservable(this.id).pipe(
      switchMap((id) =>
        this.api.getProduct(id).pipe(
          map((product): ProductState => ({ status: 'done', product })),
          catchError((error) =>
            of<ProductState>({
              status: 'error',
              message: describeError(error),
              notFound: error?.status === 404,
            }),
          ),
          startWith<ProductState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as ProductState },
  );

  protected readonly subtitle = describeProduct;
  protected readonly linkText = offerLinkText;

  /** One store can list a product more than once, so the best offer is matched on more than the store name. */
  protected isBest(offer: Offer, product: Product): boolean {
    const best = product.bestOffer;
    return !!best && offer.store === best.store && offer.price === best.price && offer.url === best.url;
  }

  protected readonly offersByPrice = computed(() => {
    const s = this.state();
    return s.status === 'done' ? [...s.product.offers].sort((a, b) => a.price - b.price) : [];
  });

  private readonly highest = computed(() => Math.max(1, ...this.offersByPrice().map((o) => o.price)));

  protected barWidth(price: number): number {
    return Math.round((price / this.highest()) * 100);
  }
}
