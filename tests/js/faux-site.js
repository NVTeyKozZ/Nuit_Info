// La frise chargée sans navigateur : faux serveur, fausse page et fausse horloge.
import { vi } from 'vitest';
import { fauxElement } from './faux-dom.js';

// Volontairement dans le désordre ; la page secrète (avec une url) n'est pas dans la frise.
export const INDEX = {
  b: { titre: 'B', date: '2009-01-01', tags: ['Ia'] },
  a: { titre: 'A', date: '2007-01-01', tags: ['ia', 'web'] },
  c: { titre: 'C', date: '2031-01-01' },
  secret: { titre: 'S', date: '2043-01-01', url: 'page.html' },
};
export const SITE = {
  './resource/master.json': INDEX,
  './resource/a.md': 'premier ![image](a.png)',
  './resource/b.md': 'second <script>',
  './resource/c.md': 'troisième',
};

const vraiDelai = globalThis.setTimeout;
export const attendre = () => new Promise((fini) => vraiDelai(fini));

// Tout ce qu'un test peut observer ou changer ; remis à neuf par installer().
export const monde = {};
export const el = (id) => (monde.page[id] ??= fauxElement());
export const surFenetre = (type) => Promise.all((monde.fenetre[type] ?? []).map((ecouteur) => ecouteur()));
export const appelsVers = (url) => monde.appels.filter((appel) => appel === url).length;

const reponse = (corps, status) => ({ ok: status === 200, status, json: async () => corps, text: async () => corps });

// Un nombre dans « pannes » fait échouer autant de fois ; « codes » force une réponse HTTP.
async function fauxFetch(url) {
  monde.appels.push(url);
  const restantes = monde.pannes.get(url) ?? 0;
  // « eteint » : une machine qui ne répond jamais.
  if (restantes > 0 || url?.includes('//eteint')) {
    monde.pannes.set(url, restantes - 1);
    throw new TypeError('personne ne répond');
  }
  if (monde.codes.has(url)) return reponse('', monde.codes.get(url));
  return url in monde.fichiers ? reponse(monde.fichiers[url], 200) : reponse('', 404);
}

export function installer() {
  Object.assign(monde, {
    page: {}, appels: [], pannes: new Map(), codes: new Map(), fichiers: {},
    document: {}, fenetre: {}, delais: [], retenus: new Set(), scripts: [], ajoutes: [],
    adresse: undefined, tic: undefined,
  });
  vi.stubGlobal('fetch', fauxFetch);
  // Les pauses sont notées puis écourtées ; les durées « retenues » ne sonnent jamais.
  vi.stubGlobal('setTimeout', (action, duree) => {
    monde.delais.push(duree);
    return monde.retenus.has(duree) ? 0 : vraiDelai(action);
  });
  vi.stubGlobal('setInterval', (action) => { monde.tic = action; });
  vi.stubGlobal('window', {
    addEventListener: (type, ecouteur) => { (monde.fenetre[type] ??= []).push(ecouteur); },
  });
  vi.stubGlobal('document', {
    readyState: 'complete',
    visibilityState: 'visible',
    head: { append: (script) => { monde.ajoutes.push(script); } },
    getElementById: el,
    createElement: () => fauxElement(),
    querySelectorAll: () => monde.scripts,
    addEventListener: (type, ecouteur) => { monde.document[type] = ecouteur; },
  });
  vi.stubGlobal('history', { replaceState: (_, __, url) => { monde.adresse = url; } });
  vi.stubGlobal('marked', { parse: (texte) => `<p>${texte}</p>` });
  vi.stubGlobal('DOMPurify', { sanitize: (html) => html.replaceAll('<script>', '') });
  vi.spyOn(console, 'error').mockImplementation(() => {});
}

export async function charger(fichiers, hash = '', hostname = '') {
  monde.fichiers = fichiers;
  vi.stubGlobal('location', { hash, hostname });
  vi.resetModules();
  await import('../../public/artical-handler.js');
}
