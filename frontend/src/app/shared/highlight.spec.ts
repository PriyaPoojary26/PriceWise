import { splitByQuery } from './highlight';

const marked = (text: string, query: string) =>
  splitByQuery(text, query)
    .filter((p) => p.match)
    .map((p) => p.text);

describe('splitByQuery', () => {
  it('marks the searched words, ignoring case, as one block when they appear together', () => {
    expect(marked('Apple iPhone 15 Pro (128 GB)', 'iphone 15')).toEqual(['iPhone 15']);
    expect(marked('15 inch case for Apple iPhone', 'iphone 15')).toEqual(['15', 'iPhone']);
  });

  it('keeps the full text in order', () => {
    const parts = splitByQuery('realme Buds T200x with ANC', 'buds t200x');
    expect(parts.map((p) => p.text).join('')).toBe('realme Buds T200x with ANC');
  });

  it('matches across hyphens and spaces', () => {
    expect(marked('Sony WH1000XM5 Black', 'wh-1000xm5')).toEqual(['WH1000XM5']);
    expect(marked('Sony WH-1000XM5 Black', 'wh1000xm5')).toEqual(['WH-1000XM5']);
  });

  it('marks a decimal like 1.43 as one word', () => {
    expect(marked('boAt Ultima Prime 1.43 Inch AMOLED Display', 'boat 1.43 amoled')).toEqual([
      'boAt',
      '1.43',
      'AMOLED',
    ]);
  });

  it('marks nothing without a search', () => {
    expect(splitByQuery('Galaxy S24', '')).toEqual([{ text: 'Galaxy S24', match: false }]);
  });

  it('treats regex characters in the search as plain text', () => {
    expect(marked('C++ Primer (5th)', 'c++ (5th)')).toEqual(['5th']);
  });
});
