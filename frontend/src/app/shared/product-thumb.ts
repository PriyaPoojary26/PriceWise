import { Component, computed, input, signal } from '@angular/core';
import { Product } from '../core/models';

/** The product photo when a store provided one (and it loads), otherwise the brand's initials. */
@Component({
  selector: 'app-product-thumb',
  template: `
    @let url = product().imageUrl;
    @if (url && !failed()) {
      <img class="thumb" [class.large]="large()" [src]="url" alt="" loading="lazy"
        referrerpolicy="no-referrer" (error)="failed.set(true)" />
    } @else {
      <div class="thumb" [class.large]="large()" aria-hidden="true">{{ initials() }}</div>
    }
  `,
})
export class ProductThumb {
  readonly product = input.required<Pick<Product, 'title' | 'brand' | 'imageUrl'>>();
  readonly large = input(false);

  protected readonly failed = signal(false);
  protected readonly initials = computed(() =>
    (this.product().brand ?? this.product().title).slice(0, 2).toUpperCase(),
  );
}
