import { Routes } from '@angular/router';

// Pages are lazy-loaded, so the home page downloads only what it needs.
export const routes: Routes = [
  {
    path: '',
    title: 'PriceWise · Compare prices across stores',
    loadComponent: () => import('./pages/home-page').then((m) => m.HomePage),
  },
  {
    path: 'search',
    title: 'Search results · PriceWise',
    loadComponent: () => import('./pages/search-page').then((m) => m.SearchPage),
  },
  {
    path: 'product/:id',
    title: 'Compare prices · PriceWise',
    loadComponent: () => import('./pages/product-page').then((m) => m.ProductPage),
  },
  {
    path: '**',
    title: 'Not found · PriceWise',
    loadComponent: () => import('./pages/not-found-page').then((m) => m.NotFoundPage),
  },
];
