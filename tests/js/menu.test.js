import { beforeEach, describe, expect, it, vi } from 'vitest';

let cliquer;
let style;

beforeEach(async () => {
  style = null;
  const menu = { getAttribute: () => style, setAttribute: (_, valeur) => { style = valeur; } };
  const bouton = { addEventListener: (_, ecouteur) => { cliquer = ecouteur; } };
  vi.stubGlobal('document', { querySelector: (s) => (s === '.menu_button' ? bouton : menu) });
  vi.resetModules();
  await import('../../public/index.js');
});

describe('menu', () => {
  it("s'ouvre puis se referme", () => {
    cliquer();
    expect(style).toBe('display: block;');

    cliquer();
    expect(style).toBe('display: none');
  });
});
