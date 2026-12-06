import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found-page',
  imports: [RouterLink],
  template: `
    <div class="card notice center">
      <h1>Page not found</h1>
      <p class="muted">That page doesn’t exist.</p>
      <a class="button" routerLink="/">Go to search</a>
    </div>
  `,
})
export class NotFoundPage {}
