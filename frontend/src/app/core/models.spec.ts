import { isGoogleLink, offerLinkText } from './models';

describe('offer links', () => {
  it('knows when a link goes to Google instead of the store', () => {
    expect(isGoogleLink('https://www.google.co.in/search?ibp=oshop&q=boat')).toBe(true);
    expect(isGoogleLink('https://www.google.com/shopping/product/1')).toBe(true);
    expect(isGoogleLink('https://www.flipkart.com/p/1')).toBe(false);
    expect(isGoogleLink('https://notgoogle.com/x')).toBe(false);
    expect(isGoogleLink('not a url')).toBe(false);
  });

  it('never promises the store when the link opens Google', () => {
    expect(offerLinkText({ store: 'Flipkart', url: 'https://www.flipkart.com/p/1' }, 'Buy at')).toBe('Buy at Flipkart');
    expect(offerLinkText({ store: 'BoAt', url: 'https://www.google.co.in/search?q=x' }, 'Buy at')).toBe('View on Google');
  });
});
