import { beforeEach, describe, expect, it, vi } from 'vitest';

const INDEX = { '2007-a': { titre: 'A', tags: [] }, '2009-b': { titre: 'B', tags: [] } };
const reponse = (corps, ok = true) => ({ ok, status: ok ? 200 : 404, json: async () => corps, text: async () => corps });

let bloc;
let curseur;
let changer;
let demandes;

async function charger(fichiers) {
  demandes = [];
  vi.stubGlobal('fetch', async (url) => {
    demandes.push(url);
    return url in fichiers ? reponse(fichiers[url]) : reponse('', false);
  });
  vi.resetModules();
  await import('../../public/artical-handler.js');
}

beforeEach(() => {
  bloc = { innerHTML: '' };
  curseur = { max: 0, value: 0, addEventListener: (_, ecouteur) => { changer = ecouteur; } };
  vi.stubGlobal('document', { querySelector: () => bloc, getElementById: () => curseur });
  vi.stubGlobal('marked', { parse: (texte) => `<p>${texte}</p>` });
  vi.stubGlobal('DOMPurify', { sanitize: (html) => html.replaceAll('<script>', '') });
  vi.spyOn(console, 'log').mockImplementation(() => {});
  vi.spyOn(console, 'error').mockImplementation(() => {});
});

const SITE = {
  './resource/master.json': INDEX,
  './resource/2007-a.md': 'premier ![image](a.png)',
  './resource/2009-b.md': 'second <script>',
};

describe('affichage des articles', () => {
  it("lit l'index dans resource/ et affiche le premier article", async () => {
    await charger(SITE);

    expect(demandes).toEqual(['./resource/master.json', './resource/2007-a.md']);
    expect(bloc.innerHTML).toBe('<p>premier ![image](./resource/a.png)</p>');
  });

  it('règle le curseur sur le nombre d’articles', async () => {
    await charger(SITE);

    expect(curseur.max).toBe(1);
  });

  it("change d'article avec le curseur et nettoie le HTML", async () => {
    await charger(SITE);
    curseur.value = 1;

    await changer();

    expect(bloc.innerHTML).toBe('<p>second </p>');
  });

  it('signale un article introuvable', async () => {
    await charger({ './resource/master.json': INDEX });

    expect(bloc.innerHTML).toContain('Article introuvable');
  });

  it('ne plante pas sans index', async () => {
    await charger({});

    expect(curseur.max).toBe(0);
  });
});
