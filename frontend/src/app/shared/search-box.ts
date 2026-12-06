import { Component, effect, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';

/** The search form used on the home page (large) and in the header (compact). */
@Component({
  selector: 'app-search-box',
  template: `
    <form class="search-box" [class.compact]="compact()" role="search" (submit)="submit($event)">
      <label class="visually-hidden" [attr.for]="inputId">Search for a product</label>
      <input
        [id]="inputId"
        type="search"
        name="q"
        autocomplete="off"
        maxlength="100"
        [placeholder]="compact() ? 'Search products' : 'Try “iPhone 15” or “Sony headphones”'"
        [value]="text()"
        (input)="onInput($event)"
        [attr.aria-invalid]="hint() ? true : null"
        [attr.aria-describedby]="hint() ? inputId + '-hint' : null"
      />
      <button type="submit">Compare</button>
    </form>
    @if (hint()) {
      <p class="search-hint" [id]="inputId + '-hint'">{{ hint() }}</p>
    }
  `,
})
export class SearchBox {
  private static nextId = 0;
  private readonly router = inject(Router);

  readonly initial = input('');
  readonly compact = input(false);

  protected readonly inputId = `search-${SearchBox.nextId++}`;
  protected readonly text = signal('');
  protected readonly hint = signal('');

  constructor() {
    // Keep the box in step with the current search, e.g. after the back button.
    effect(() => this.text.set(this.initial()));
  }

  protected onInput(event: Event): void {
    this.text.set((event.target as HTMLInputElement).value);
    this.hint.set('');
  }

  protected submit(event: Event): void {
    event.preventDefault();
    const query = this.text().trim();
    if (query.length < 2) {
      this.hint.set('Type at least 2 characters.');
      return;
    }
    this.router.navigate(['/search'], { queryParams: { q: query } });
  }
}
