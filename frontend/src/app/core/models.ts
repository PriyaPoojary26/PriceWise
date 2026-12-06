// Shapes of the PriceWise API's JSON responses (see backend/src/PriceWise.Domain and Application/Search).

export type SortOption = 'Relevance' | 'PriceLowToHigh' | 'PriceHighToLow' | 'Rating';

export const SORT_OPTIONS: ReadonlyArray<{ value: SortOption; label: string }> = [
  { value: 'Relevance', label: 'Relevance' },
  { value: 'PriceLowToHigh', label: 'Price: low to high' },
  { value: 'PriceHighToLow', label: 'Price: high to low' },
  { value: 'Rating', label: 'Rating' },
];

export function isSortOption(value: unknown): value is SortOption {
  return SORT_OPTIONS.some((o) => o.value === value);
}

export interface Offer {
  store: string;
  title: string;
  price: number;
  mrp: number | null;
  currency: string;
  url: string;
  brand: string | null;
  category: string | null;
  imageUrl: string | null;
  rating: number | null;
  reviewCount: number | null;
  inStock: boolean;
  delivery: string | null;
  fetchedAt: string;
  discountPercent: number | null;
}

export interface Product {
  id: string;
  title: string;
  brand: string | null;
  category: string | null;
  imageUrl: string | null;
  offers: Offer[];
  bestOffer: Offer | null;
  lowestPrice: number | null;
  highestPrice: number | null;
  savings: number | null;
  averageRating: number | null;
}

export interface SourceStatus {
  store: string;
  succeeded: boolean;
  offerCount: number;
  elapsedMs: number;
  error: string | null;
}

export interface SearchResult {
  query: string;
  products: Product[];
  sources: SourceStatus[];
  fetchedAt: string;
  fromCache: boolean;
  /** True when live prices were unavailable and the results are simulated demo data. */
  isDemo: boolean;
}

/** "Apple · Mobiles", leaving out whichever parts a store didn't provide. */
export function describeProduct(product: Pick<Product, 'brand' | 'category'>): string {
  return [product.brand, product.category].filter(Boolean).join(' · ');
}
