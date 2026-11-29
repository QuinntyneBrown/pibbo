import { BrowserTaglineStore } from './browser-tagline-store';

describe('BrowserTaglineStore', () => {
  const store = new BrowserTaglineStore();
  const line = 'Counting and sounds, one step at a time.';

  beforeEach(() => localStorage.clear());

  it('keeps the tagline under pibbo:tagline and reads it back', () => {
    store.save(line);
    expect(localStorage.getItem('pibbo:tagline')).toBe(JSON.stringify(line));
    expect(store.read()).toBe(line);
  });

  it('reads nothing, a damaged value or a refused tagline as none', () => {
    expect(store.read()).toBeNull();
    localStorage.setItem('pibbo:tagline', '"Count');
    expect(store.read()).toBeNull();
    localStorage.setItem('pibbo:tagline', '"<b>Pibbo</b>"');
    expect(store.read()).toBeNull();
    localStorage.setItem('pibbo:tagline', '{"tagline":"Pibbo"}');
    expect(store.read()).toBeNull();
  });

  it('clears the tagline and nothing else', () => {
    store.save(line);
    localStorage.setItem('pibbo:volume', '"loud"');
    store.clear();
    expect(localStorage.getItem('pibbo:tagline')).toBeNull();
    expect(localStorage.getItem('pibbo:volume')).toBe('"loud"');
  });

  it('reads none and throws nothing when storage throws', () => {
    const spies = (['getItem', 'setItem', 'removeItem'] as const).map((method) =>
      vi.spyOn(Storage.prototype, method).mockImplementation(() => {
        throw new Error('denied');
      }),
    );
    expect(store.read()).toBeNull();
    expect(() => store.save(line)).not.toThrow();
    expect(() => store.clear()).not.toThrow();
    for (const spy of spies) spy.mockRestore();
  });
});
