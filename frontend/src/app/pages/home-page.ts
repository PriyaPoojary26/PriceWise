import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';
import { PriceApi } from '../core/price-api';
import { SearchBox } from '../shared/search-box';

@Component({
  selector: 'app-home-page',
  imports: [RouterLink, SearchBox],
  template: `
    <section class="hero">
      <h1>One search. Every store’s price.</h1>
      <p class="lead">
        Stop opening five tabs to find the best deal. PriceWise checks the stores for you and puts their prices side by side.
      </p>
      <app-search-box />

      <div class="chips" aria-label="Popular searches">
        <span class="muted small">Popular:</span>
        @for (term of popular; track term) {
          <a class="chip" [routerLink]="['/search']" [queryParams]="{ q: term }">{{ term }}</a>
        }
      </div>
    </section>

    <section class="steps" aria-labelledby="how-heading">
      <h2 id="how-heading">How it works</h2>
      <ol>
        <li class="card">
          <strong>1. Search once</strong>
          <span class="muted">Type a product name, like “Galaxy S24”.</span>
        </li>
        <li class="card">
          <strong>2. We ask every store</strong>
          <span class="muted">All stores are checked at the same time, so results arrive in about a second.</span>
        </li>
        <li class="card">
          <strong>3. Compare and save</strong>
          <span class="muted">The same product from different stores is grouped together, with the cheapest highlighted.</span>
        </li>
      </ol>
    </section>

    @if (stores().length) {
      <p class="muted small center">Prices from: {{ stores().join(', ') }}</p>
    }
  `,
})
export class HomePage {
  protected readonly popular = ['Galaxy S24', 'Sony WH-1000XM5', 'OnePlus Nord', 'boAt Airdopes', 'MacBook Air'];

  // If the API is down, the home page still works; it just doesn't list the stores.
  protected readonly stores = toSignal(
    inject(PriceApi).getStores().pipe(catchError(() => of([] as string[]))),
    { initialValue: [] as string[] },
  );
}
