import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { SearchBox } from './search-box';

describe('SearchBox', () => {
  async function setup() {
    TestBed.configureTestingModule({ imports: [SearchBox], providers: [provideRouter([])] });
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(SearchBox);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const input = element.querySelector('input')!;
    const form = element.querySelector('form')!;

    const search = async (text: string) => {
      input.value = text;
      input.dispatchEvent(new Event('input'));
      form.dispatchEvent(new Event('submit'));
      await fixture.whenStable();
    };
    return { element, navigate, search };
  }

  it('opens the results page with the trimmed search text', async () => {
    const { navigate, search } = await setup();
    await search('  galaxy s24  ');
    expect(navigate).toHaveBeenCalledWith(['/search'], { queryParams: { q: 'galaxy s24' } });
  });

  it('asks for at least 2 characters instead of searching', async () => {
    const { element, navigate, search } = await setup();
    await search(' a ');
    expect(navigate).not.toHaveBeenCalled();
    expect(element.querySelector('.search-hint')?.textContent).toContain('at least 2 characters');
  });
});
