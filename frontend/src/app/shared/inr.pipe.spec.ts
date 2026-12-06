import { InrPipe } from './inr.pipe';

describe('InrPipe', () => {
  const pipe = new InrPipe();

  it('uses Indian digit grouping with no decimals', () => {
    expect(pipe.transform(129900)).toBe('₹1,29,900');
    expect(pipe.transform(1099.4)).toBe('₹1,099');
  });

  it('shows a dash when there is no price', () => {
    expect(pipe.transform(null)).toBe('—');
    expect(pipe.transform(undefined)).toBe('—');
  });
});
