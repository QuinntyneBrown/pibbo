import { CHILD_NAME_MOST, childName, nameInitial, withName } from './child-name';

describe('childName', () => {
  it('keeps a name of letters, trimmed and with single spaces', () => {
    expect(childName('Maya')).toBe('Maya');
    expect(childName('  Maya   Rose ')).toBe('Maya Rose');
    expect(childName("Zoë-Jane O'Neil")).toBe("Zoë-Jane O'Neil");
    expect(childName('Siân')).toBe('Siân');
    expect(childName('Aarav’s')).toBe('Aarav’s');
    expect(childName('María José')).toBe('María José');
    expect(childName('张伟')).toBe('张伟');
  });

  it('keeps at most 20 characters, counted as letters a person sees', () => {
    expect(CHILD_NAME_MOST).toBe(20);
    expect(childName('A'.repeat(20))).toBe('A'.repeat(20));
    expect(childName('A'.repeat(21))).toBeNull();
  });

  it('counts anything else as no name: empty, digits, symbols, markup, non-strings', () => {
    for (const value of [
      '',
      '   ',
      'Maya2',
      '<b>Maya</b>',
      'Maya!',
      'Ma\nya',
      '-',
      "'",
      null,
      undefined,
      42,
      { name: 'Maya' },
      ['Maya'],
    ]) {
      expect(childName(value), String(value)).toBeNull();
    }
  });
});

describe('nameInitial', () => {
  it('is the first letter, in upper case', () => {
    expect(nameInitial('maya')).toBe('M');
    expect(nameInitial('Élodie')).toBe('É');
    expect(nameInitial("o'Neil")).toBe('O');
  });
});

describe('withName', () => {
  it('ends a line with the name before its last mark', () => {
    expect(withName('Look what you can do!', 'Maya')).toBe('Look what you can do, Maya!');
    expect(withName('Well done.', 'Maya')).toBe('Well done, Maya.');
  });

  it('leaves the line as it is with no name', () => {
    expect(withName('Look what you can do!', null)).toBe('Look what you can do!');
  });
});
