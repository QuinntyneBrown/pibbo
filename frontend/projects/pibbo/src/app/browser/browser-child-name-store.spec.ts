import { BrowserChildNameStore } from './browser-child-name-store';

describe('BrowserChildNameStore', () => {
  const store = new BrowserChildNameStore();

  beforeEach(() => localStorage.clear());

  it('keeps the name under pibbo:name and reads it back', () => {
    store.save('Maya');
    expect(localStorage.getItem('pibbo:name')).toBe('"Maya"');
    expect(store.read()).toBe('Maya');
  });

  it('reads nothing, a damaged value or a refused name as no name', () => {
    expect(store.read()).toBeNull();
    localStorage.setItem('pibbo:name', '"Ma');
    expect(store.read()).toBeNull();
    localStorage.setItem('pibbo:name', '"<b>Maya</b>"');
    expect(store.read()).toBeNull();
    localStorage.setItem('pibbo:name', '{"name":"Maya"}');
    expect(store.read()).toBeNull();
  });

  it('clears the name and nothing else', () => {
    store.save('Maya');
    localStorage.setItem('pibbo:volume', '"loud"');
    store.clear();
    expect(localStorage.getItem('pibbo:name')).toBeNull();
    expect(localStorage.getItem('pibbo:volume')).toBe('"loud"');
  });

  it('reads no name and throws nothing when storage throws', () => {
    const spies = (['getItem', 'setItem', 'removeItem'] as const).map((method) =>
      vi.spyOn(Storage.prototype, method).mockImplementation(() => {
        throw new Error('denied');
      }),
    );
    expect(store.read()).toBeNull();
    expect(() => store.save('Maya')).not.toThrow();
    expect(() => store.clear()).not.toThrow();
    for (const spy of spies) spy.mockRestore();
  });
});
