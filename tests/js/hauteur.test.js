import { beforeEach, describe, expect, it, vi } from 'vitest';

// Le petit script chargé par les easter eggs quand la frise les affiche dans une carte.
let envois;
let observer;
let classes;
let hauteur;

async function charger({ dansUneCarte = true, referrer = 'http://frise.test:8000/page' } = {}) {
  const fenetre = {};
  fenetre.parent = dansUneCarte ? { postMessage: (...envoi) => envois.push(envoi) } : fenetre;
  vi.stubGlobal('window', fenetre);
  vi.stubGlobal('document', {
    referrer,
    body: {},
    documentElement: { classList: { add: (c) => classes.push(c) }, getBoundingClientRect: () => ({ height: hauteur }) },
  });
  vi.stubGlobal('ResizeObserver', class {
    constructor(rappel) { observer = rappel; }
    observe() {}
  });
  vi.resetModules();
  await import('../../easteregg/casino/Casino.Server/wwwroot/hauteur.js');
}

beforeEach(() => {
  envois = [];
  classes = [];
  hauteur = 640.2;
});

describe('hauteur annoncée à la frise', () => {
  it("annonce sa hauteur à l'adresse de la frise, puis à chaque changement", async () => {
    await charger();
    hauteur = 900;
    observer();

    expect(classes).toEqual(['integre']);
    expect(envois).toEqual([
      [{ type: 'hauteur', hauteur: 641 }, 'http://frise.test:8000'],
      [{ type: 'hauteur', hauteur: 900 }, 'http://frise.test:8000'],
    ]);
  });

  it.each([
    ['ouverte dans son propre onglet', { dansUneCarte: false }],
    ['sans adresse connue pour la frise', { referrer: '' }],
  ])('se tait quand la page est %s', async (_, options) => {
    await charger(options);

    expect(envois).toEqual([]);
    expect(classes).toEqual([]);
  });
});
