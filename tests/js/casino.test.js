import { beforeEach, describe, expect, it, vi } from 'vitest';

const ORIGINE = 'http://casino.test';
let recevoir;
let cadre;

beforeEach(async () => {
  cadre = { contentWindow: { postMessage: vi.fn() } };
  vi.stubGlobal('window', { addEventListener: (_, ecouteur) => { recevoir = ecouteur; } });
  vi.stubGlobal('document', { getElementById: () => cadre });
  vi.stubGlobal('location', { origin: ORIGINE });
  vi.resetModules();
  await import('../../easteregg/casino/Casino.Server/wwwroot/casino.js');
});

const pret = (surcharge = {}) => recevoir({
  origin: ORIGINE, source: cadre.contentWindow, data: { type: 'casino-pret' }, ...surcharge,
});

describe('pont entre la page et le jeu Godot', () => {
  it("transmet l'état à l'iframe, à la même origine", () => {
    window.casino.envoyer({ jeu: 'roulette' });

    expect(cadre.contentWindow.postMessage).toHaveBeenCalledWith({ jeu: 'roulette' }, ORIGINE);
  });

  it('renvoie le dernier état quand le jeu se déclare prêt', () => {
    window.casino.envoyer({ jeu: 'duel' });
    cadre.contentWindow.postMessage.mockClear();

    pret();

    expect(cadre.contentWindow.postMessage).toHaveBeenCalledOnce();
  });

  it("n'envoie rien tant qu'aucun état n'existe", () => {
    pret();

    expect(cadre.contentWindow.postMessage).not.toHaveBeenCalled();
  });

  it.each([
    ['une autre origine', { origin: 'http://pirate.test' }],
    ['une autre fenêtre', { source: {} }],
    ['un autre message', { data: { type: 'autre' } }],
    ['un message vide', { data: null }],
  ])('ignore %s', (_, surcharge) => {
    window.casino.envoyer({ jeu: 'machine' });
    cadre.contentWindow.postMessage.mockClear();

    pret(surcharge);

    expect(cadre.contentWindow.postMessage).not.toHaveBeenCalled();
  });

  it("ne plante pas si l'iframe est absente", () => {
    cadre = null;

    expect(() => window.casino.envoyer({ jeu: 'cartes' })).not.toThrow();
  });
});
