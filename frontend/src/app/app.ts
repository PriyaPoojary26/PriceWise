import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { SearchBox } from './shared/search-box';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, SearchBox],
  templateUrl: './app.html',
})
export class App {
  private readonly router = inject(Router);

  private readonly url = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map((e) => e.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );

  /** The home page has its own big search box, so the header one is hidden there. */
  protected isHome(): boolean {
    return this.url().split('?')[0] === '/';
  }

  /** The current search text, so the header box shows what was searched. */
  protected currentQuery(): string {
    return this.router.parseUrl(this.url()).queryParams['q'] ?? '';
  }
}
