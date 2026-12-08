import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Product, describeProduct, offerLinkText } from '../core/models';
import { Highlight } from './highlight';
import { InrPipe } from './inr.pipe';
import { ProductThumb } from './product-thumb';

/**
 * One product in the search results, with every store's price side by side. The searched-for words are
 * highlighted in the title. The "featured" version is the larger "Best match" spotlight at the top.
 */
@Component({
  selector: 'app-product-card',
  imports: [RouterLink, InrPipe, ProductThumb, Highlight],
  template: `
    @let p = product();
    <article class="card product-card" [class.featured]="featured()">
      @if (featured()) {
        <p class="spotlight-label">★ Best match for your search</p>
      }
      <app-product-thumb [product]="p" [large]="featured()" />

      <div class="product-main">
        @if (subtitle()) {
          <p class="eyebrow">{{ subtitle() }}</p>
        }
        <h2 class="product-title">
          <a [routerLink]="['/product', p.id]" [queryParams]="{ q: query() || null }">
            <app-highlight [text]="p.title" [query]="query()" />
          </a>
        </h2>
        @if (p.averageRating) {
          <p class="muted small">★ {{ p.averageRating }} average across stores</p>
        }

        <ul class="store-prices" [attr.aria-label]="'Prices for ' + p.title">
          @for (offer of offersByPrice(); track $index) {
            <li [class.best]="offer === p.offers[bestIndex()]">
              <span class="store-name">{{ offer.store }}</span>
              <span class="price">{{ offer.price | inr }}</span>
            </li>
          }
        </ul>
      </div>

      <div class="product-side">
        <p class="muted small">Best price</p>
        <p class="best-price">{{ p.lowestPrice | inr }}</p>
        <p class="small">at <strong>{{ p.bestOffer?.store }}</strong></p>
        @if (p.savings) {
          <p class="savings">Save {{ p.savings | inr }}</p>
        }
        @if (featured() && p.bestOffer; as best) {
          <a class="button" [href]="best.url" target="_blank" rel="noopener noreferrer">
            {{ linkText(best, 'Buy at') }} ↗
          </a>
        }
        <a class="button secondary" [routerLink]="['/product', p.id]" [queryParams]="{ q: query() || null }">
          {{ p.offers.length > 1 ? 'Compare ' + p.offers.length + ' offers' : 'View details' }}
        </a>
      </div>
    </article>
  `,
})
export class ProductCard {
  readonly product = input.required<Product>();
  /** The search, so its words can be highlighted. */
  readonly query = input('');
  readonly featured = input(false);

  protected readonly subtitle = computed(() => describeProduct(this.product()));
  protected readonly linkText = offerLinkText;

  protected readonly offersByPrice = computed(() =>
    [...this.product().offers].sort((a, b) => a.price - b.price),
  );

  /** The best offer as an index into offers, since one store can list a product more than once. */
  protected readonly bestIndex = computed(() => {
    const { offers, bestOffer } = this.product();
    return offers.findIndex(
      (o) => o.store === bestOffer?.store && o.price === bestOffer?.price && o.url === bestOffer?.url,
    );
  });
}
