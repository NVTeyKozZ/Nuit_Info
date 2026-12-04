import { beforeEach, describe, expect, it, vi } from 'vitest';
import { fauxElement } from './faux-dom.js';

let menu;
let bouton;
let entree;
let fenetre;

beforeEach(async () => {
  menu = fauxElement({ hidden: true });
  bouton = fauxElement();
  entree = fauxElement({ dataset: { fenetre: 'credits' } });
  fenetre = fauxElement({ showModal: vi.fn() });
  vi.stubGlobal('document', {
    querySelector: (s) => (s === '.menu_button' ? bouton : menu),
    querySelectorAll: () => [entree],
    getElementById: (id) => (id === 'credits' ? fenetre : null),
  });
  vi.resetModules();
  await import('../../public/index.js');
});

describe('menu', () => {
  it("s'ouvre puis se referme", () => {
    bouton.declencher('click');
    expect(menu.hidden).toBe(false);
    expect(bouton.attributs['aria-expanded']).toBe('true');

    bouton.declencher('click');
    expect(menu.hidden).toBe(true);
  });

  it('ouvre la fenêtre demandée et referme le menu', () => {
    bouton.declencher('click');

    entree.declencher('click');

    expect(fenetre.showModal).toHaveBeenCalledOnce();
    expect(menu.hidden).toBe(true);
  });
});
