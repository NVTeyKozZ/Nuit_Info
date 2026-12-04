import { beforeEach, describe, expect, it, vi } from 'vitest';
import { fauxElement } from './faux-dom.js';

// Volontairement dans le désordre ; la page secrète (avec une url) n'est pas dans la frise.
const INDEX = {
  b: { titre: 'B', date: '2009-01-01', tags: ['Ia'] },
  a: { titre: 'A', date: '2007-01-01', tags: ['ia', 'web'] },
  c: { titre: 'C', date: '2031-01-01' },
  secret: { titre: 'S', date: '2043-01-01', url: 'page.html' },
};
const SITE = {
  './resource/master.json': INDEX,
  './resource/a.md': 'premier ![image](a.png)',
  './resource/b.md': 'second <script>',
  './resource/c.md': 'troisième',
};
const reponse = (corps, ok = true) => ({ ok, status: ok ? 200 : 404, json: async () => corps, text: async () => corps });

let page;
let stockage;
let clavier;
let adresse;

const el = (id) => (page[id] ??= fauxElement());
const attendre = () => new Promise((fini) => setTimeout(fini));

async function charger(fichiers, hash = '', hostname = '') {
  vi.stubGlobal('fetch', async (url) => {
    if (url.startsWith('http://eteint')) throw new TypeError('personne ne répond');
    return url in fichiers ? reponse(fichiers[url]) : reponse('', false);
  });
  vi.stubGlobal('location', { hash, hostname });
  vi.resetModules();
  await import('../../public/artical-handler.js');
}

beforeEach(() => {
  page = {};
  stockage = new Map();
  vi.stubGlobal('localStorage', { getItem: (c) => stockage.get(c) ?? null, setItem: (c, v) => stockage.set(c, v) });
  vi.stubGlobal('document', {
    getElementById: el,
    createElement: () => fauxElement(),
    addEventListener: (_, ecouteur) => { clavier = ecouteur; },
  });
  vi.stubGlobal('history', { replaceState: (_, __, url) => { adresse = url; } });
  vi.stubGlobal('marked', { parse: (texte) => `<p>${texte}</p>` });
  vi.stubGlobal('DOMPurify', { sanitize: (html) => html.replaceAll('<script>', '') });
  vi.spyOn(console, 'error').mockImplementation(() => {});
});

describe('frise des inventions', () => {
  it('commence par la plus ancienne et ignore la page secrète', async () => {
    await charger(SITE);

    expect(el('article').innerHTML).toBe('<p>premier ![image](./resource/a.png)</p>');
    expect(el('annee').textContent).toBe('2007');
    expect(el('position').textContent).toBe('1 / 3');
    expect([el('debut').textContent, el('fin').textContent]).toEqual(['2007', '2031']);
    expect(el('year_slider').max).toBe(2);
    expect(adresse).toBe('#a');
  });

  it("ouvre l'article demandé dans l'adresse", async () => {
    await charger(SITE, '#c');

    expect(el('annee').textContent).toBe('2031');
  });

  it('suit le curseur et nettoie le HTML', async () => {
    await charger(SITE);
    el('year_slider').value = '1';

    await el('year_slider').declencher('input');

    expect(el('article').innerHTML).toBe('<p>second </p>');
  });

  it('boucle avec les boutons', async () => {
    await charger(SITE);

    await el('avant').declencher('click');
    expect(el('annee').textContent).toBe('2031');

    await el('apres').declencher('click');
    expect(el('annee').textContent).toBe('2007');
  });

  it('change toujours d’invention au hasard', async () => {
    await charger(SITE);
    for (let i = 0; i < 20; i++) {
      const avant = el('position').textContent;
      await el('hasard').declencher('click');
      expect(el('position').textContent).not.toBe(avant);
    }
  });

  it('obéit aux flèches du clavier, sauf sur le curseur', async () => {
    await charger(SITE);

    clavier({ key: 'ArrowRight', target: {} });
    await attendre();
    expect(el('annee').textContent).toBe('2009');

    clavier({ key: 'ArrowLeft', target: {} });
    await attendre();
    clavier({ key: 'ArrowRight', target: el('year_slider') });
    await attendre();
    expect(el('annee').textContent).toBe('2007');
  });

  it('propose les inventions qui partagent un mot-clé', async () => {
    await charger(SITE);
    const [, voisin] = el('voir_aussi').enfants;

    expect(el('etiquettes').enfants.map((e) => e.enfants[0].textContent)).toEqual(['#ia', '#web']);
    expect(voisin.textContent).toBe('B (2009)');
    await voisin.declencher('click');
    expect(el('annee').textContent).toBe('2009');
  });

  it('remplit la fenêtre des licences et nettoie le HTML', async () => {
    await charger({ ...SITE, './resource/licences.json': [{ titre: 'Porte', mentions: ['<a href="x">SCP</a>', '<script>IA'] }] });

    expect(el('liste_licences').enfants.map((l) => l.innerHTML)).toEqual(['<strong>Porte</strong> : <a href="x">SCP</a> ; IA']);
  });

  it('le dit quand aucun crédit n’est déclaré', async () => {
    await charger(SITE);

    expect(el('liste_licences').enfants[0].textContent).toBe('Aucun crédit déclaré.');
  });

  const resultats = () => el('resultats').enfants.map((l) => l.enfants[0]?.textContent ?? l.textContent);
  const chercherEtAttendre = (mot) => {
    el('recherche').value = mot;
    return el('recherche').declencher('input');
  };
  const chercher = (mot) => {
    chercherEtAttendre(mot);
    return resultats();
  };
  const AVEC_PASSAGE = { ...SITE, './resource/passages.json': [{ titre: 'Porte', url: 'http://x/', tags: ['Porte', 'ia'] }] };

  it('cherche par mot-clé, sans tenir compte des majuscules, accents et #', async () => {
    await charger(SITE);

    expect(chercher('#ÍA')).toEqual(['A (2007)', 'B (2009)']);
    expect(chercher('we')).toEqual(['A (2007)']);
    // Seul le début compte : « eb » n'est pas « web ».
    expect(chercher('eb')).toEqual(['Rien sous ce mot-clé.']);
    expect(chercher('zzz')).toEqual(['Rien sous ce mot-clé.']);
    expect(chercher('  ')).toEqual([]);
  });

  it('ouvre un article trouvé, ou relance la recherche depuis un mot-clé', async () => {
    await charger(SITE);
    el('etiquettes').enfants[1].enfants[0].declencher('click');
    expect(el('recherche').value).toBe('web');

    chercher('ia');
    await el('resultats').enfants[1].enfants[0].declencher('click');
    expect(el('annee').textContent).toBe('2009');
  });

  it("ne révèle un passage secret qu'avec son mot exact, inconnu des articles", async () => {
    await charger(AVEC_PASSAGE);

    expect(chercher('por')).toEqual(['Rien sous ce mot-clé.']);
    await chercherEtAttendre('porte');
    expect(resultats()).toEqual(['🚪 Passage secret : Porte']);
    expect(el('resultats').enfants[0].className).toBe('carte');
    expect(el('resultats').enfants[0].enfants[0].href).toBe('http://x/');
    expect(chercher('ia')).toEqual(['A (2007)', 'B (2009)']);
  });

  it('ne propose pas une porte dont le serveur est éteint', async () => {
    await charger({ ...SITE, './resource/passages.json': [{ titre: 'Cave', url: 'http://eteint/', tags: ['cave'] }] });

    await chercherEtAttendre('cave');

    expect(resultats()).toEqual(['Rien sous ce mot-clé.']);
  });

  it('oublie la réponse d’une porte si la saisie a changé', async () => {
    await charger({ ...AVEC_PASSAGE, 'http://x/': '' });

    const lente = chercherEtAttendre('porte');
    chercher('we');
    await lente;

    expect(resultats()).toEqual(['A (2007)']);
  });

  const DEUX_PORTES = {
    ...SITE,
    './resource/passages.json': [
      { titre: 'Cave', url: 'http://x/', tags: ['cave'], indice: 'montez' },
      { titre: 'Grenier', url: 'http://x/', tags: ['grenier'] },
    ],
    'http://x/': '',
  };
  const ouvrir = async (mot) => {
    await chercherEtAttendre(mot);
    await el('resultats').enfants[0].enfants[0].declencher('click');
  };
  // Une ligne du carnet : la porte et son indice (le trophée n'a que du texte).
  const carnet = () => el('indices').enfants.map((l) => l.enfants.map((e) => e.textContent).join(' | ') || l.textContent);
  const lienDuCarnet = (i) => el('indices').enfants[i].enfants[0];

  it('note les portes ouvertes et donne leurs indices', async () => {
    await charger(DEUX_PORTES);
    expect(el('carnet').hidden).toBe(true);

    await ouvrir('cave');

    expect(el('carnet').hidden).toBe(false);
    expect(el('compte').textContent).toBe('1 / 2 portes ouvertes');
    expect(carnet()).toEqual(['🚪 Cave | montez']);
    expect(stockage.get('portes')).toBe('["Cave"]');
  });

  it('félicite quand toutes les portes sont ouvertes, puis peut tout oublier', async () => {
    stockage.set('portes', '["Cave"]');
    await charger(DEUX_PORTES);

    await ouvrir('grenier');
    expect(carnet()).toEqual(['🚪 Cave | montez', '🚪 Grenier | Aucun indice ici.', expect.stringContaining('Toutes les portes')]);
    expect(el('restantes').textContent).toBe('');

    await el('oublier').declencher('click');
    expect(el('carnet').hidden).toBe(true);
    expect(stockage.get('portes')).toBe('[]');
  });

  const PORTES_VARIEES = {
    ...SITE,
    './resource/passages.json': [
      { titre: 'Cave', url: 'http://x/', tags: ['cave'], indice: 'montez' },
      { titre: 'Puits', url: 'http://eteint/', tags: ['puits'], indice: 'creusez' },
      { titre: 'Grenier', url: 'http://x/', tags: ['grenier'] },
      { titre: 'Tour', url: 'http://x/', tags: ['tour'] },
      { titre: 'Douve', url: 'http://eteint/', tags: ['douve'] },
    ],
    'http://x/': '',
  };

  it('fait des portes déjà ouvertes des liens, seulement si leur serveur répond', async () => {
    stockage.set('portes', '["Cave","Puits"]');
    await charger(PORTES_VARIEES);

    expect(el('carnet').hidden).toBe(false);
    expect(carnet()).toEqual(['🚪 Cave | montez', 'Puits (porte fermée pour le moment) | creusez']);
    expect(lienDuCarnet(0)).toMatchObject({ href: 'http://x/', target: '_blank', rel: 'noopener' });
    expect(lienDuCarnet(1).href).toBeUndefined();
  });

  it('compte les portes actives à découvrir sans les nommer', async () => {
    stockage.set('portes', '["Cave"]');
    await charger(PORTES_VARIEES);

    expect(el('restantes').textContent).toBe('2 portes actives à découvrir.');
    expect(carnet()).toEqual(['🚪 Cave | montez']);

    await ouvrir('grenier');
    expect(el('restantes').textContent).toBe('1 porte active à découvrir.');
  });

  it('ne frappe à aucune porte tant que le carnet est vide', async () => {
    await charger(PORTES_VARIEES);
    const appels = vi.spyOn(globalThis, 'fetch');

    await el('oublier').declencher('click');

    expect(appels).not.toHaveBeenCalled();
    expect(el('restantes').textContent).toBe('');
  });

  it('affiche la frise sans attendre les portes, et oublie leur réponse après un effacement', async () => {
    stockage.set('portes', '["Cave"]');
    let repondre;
    const attente = new Promise((fini) => { repondre = fini; });
    vi.stubGlobal('location', { hash: '' });
    vi.stubGlobal('fetch', async (url) => {
      if (url === 'http://x/') await attente;
      return url in PORTES_VARIEES ? reponse(PORTES_VARIEES[url]) : reponse('', false);
    });
    vi.resetModules();
    const chargement = import('../../public/artical-handler.js');
    await vi.waitFor(() => expect(el('annee').textContent).toBe('2007'));
    expect(carnet()).toEqual(['Cave (on frappe…) | montez']);

    const effacement = el('oublier').declencher('click');
    repondre();
    await Promise.all([chargement, effacement]);

    expect(el('carnet').hidden).toBe(true);
    expect(carnet()).toEqual([]);
  });

  it('cherche les portes « localhost » sur la machine qui sert la frise', async () => {
    stockage.set('portes', '["Cave","Ailleurs"]');
    await charger({
      ...SITE,
      './resource/passages.json': [
        { titre: 'Cave', url: 'http://localhost:8043/', tags: ['cave'] },
        { titre: 'Ailleurs', url: 'http://localhost.exemple/', tags: ['ailleurs'] },
        { titre: 'Muet' },
      ],
      'http://frise.exemple:8043/': '',
      'http://localhost.exemple/': '',
    }, '', 'frise.exemple');

    expect(lienDuCarnet(0).href).toBe('http://frise.exemple:8043/');
    expect(lienDuCarnet(1).href).toBe('http://localhost.exemple/');
  });

  it('se passe de stockage quand le navigateur le refuse', async () => {
    const refus = () => { throw new Error('interdit'); };
    vi.stubGlobal('localStorage', { getItem: refus, setItem: refus });
    await charger(DEUX_PORTES);

    await ouvrir('cave');

    expect(el('compte').textContent).toBe('1 / 2 portes ouvertes');
  });

  const AVEC_CARTES = {
    ...SITE,
    './resource/passages.json': [
      { titre: 'Cave', url: 'http://x/', date: '2008-01-01', description: 'Il fait noir.', indice: 'montez', tags: ['cave'] },
      { titre: 'Grenier', url: 'http://x/', date: '2040-01-01', tags: ['grenier'] },
      { titre: 'Puits', url: 'http://eteint/', date: '2010-01-01', tags: ['puits'] },
    ],
  };
  const carte = () => el('article').enfants;

  it('glisse dans la frise une carte par easter egg dont le serveur répond', async () => {
    await charger(AVEC_CARTES);

    expect(el('year_slider').max).toBe(4);
    expect(el('position').textContent).toBe('1 / 5');
    expect([el('debut').textContent, el('fin').textContent]).toEqual(['2007', '2040']);
    expect(el('speciale').hidden).toBe(false);
  });

  it("rencontre la carte en avançant, la retourne, et l'easter egg s'affiche dedans", async () => {
    await charger(AVEC_CARTES);

    await el('apres').declencher('click');
    expect(el('annee').textContent).toBe('2008');
    expect(el('position').textContent).toBe('★ 2 / 5');
    expect(carte()[0].textContent).toBe('🃏 Carte spéciale : Cave');

    await carte()[2].declencher('click');

    const [, description, vue, secours] = carte();
    expect(description.textContent).toBe('Il fait noir.');
    expect([vue.src, vue.title, vue.className]).toEqual(['http://x/', 'Cave', 'porte-ouverte']);
    expect(secours.enfants[0].href).toBe('http://x/');
    expect(stockage.get('portes')).toBe('["Cave"]');
  });

  it('saute de carte spéciale en carte spéciale, en boucle', async () => {
    await charger(AVEC_CARTES);
    const sauter = async () => {
      await el('speciale').declencher('click');
      return el('annee').textContent;
    };

    expect([await sauter(), await sauter(), await sauter()]).toEqual(['2008', '2040', '2008']);
    await carte()[2].declencher('click');
    expect(carte()[2].title).toBe('Cave');
  });

  it("ouvre une carte demandée dans l'adresse, même sans description", async () => {
    await charger(AVEC_CARTES, `#${encodeURIComponent('porte:Grenier')}`);

    expect(el('annee').textContent).toBe('2040');
    await carte()[2].declencher('click');
    expect(carte()[1].textContent).toBe('');
  });

  it("n'ajoute aucune carte quand tous les serveurs sont éteints", async () => {
    await charger({ ...SITE, './resource/passages.json': [{ titre: 'Puits', url: 'http://eteint/' }] });

    expect(el('position').textContent).toBe('1 / 3');
  });

  it("n'envoie pas le formulaire et laisse les flèches à la recherche", async () => {
    await charger(SITE);
    const empecher = vi.fn();
    el('formulaire').declencher('submit', { preventDefault: empecher });
    clavier({ key: 'ArrowRight', target: el('recherche') });
    await attendre();

    expect(empecher).toHaveBeenCalled();
    expect(el('annee').textContent).toBe('2007');
  });

  it('tolère un article sans date et un passage sans mot-clé', async () => {
    await charger({ './resource/master.json': { x: { titre: 'X' } }, './resource/x.md': 'x', './resource/passages.json': [{ titre: 'Muet' }] });

    expect(el('annee').textContent).toBe('????');
    expect(chercher('muet')).toEqual(['Rien sous ce mot-clé.']);
  });

  it('ignore la réponse périmée quand on change vite', async () => {
    await charger(SITE);

    await Promise.all([el('apres').declencher('click'), el('avant').declencher('click')]);

    // Seule la dernière demande compte.
    expect(el('annee').textContent).toBe('2007');
  });

  it('signale un article introuvable', async () => {
    await charger({ './resource/master.json': INDEX });

    expect(el('article').innerHTML).toContain('Article introuvable');
  });

  it('ne plante pas sans index', async () => {
    await charger({});

    expect(el('article').textContent).toContain('vide');
    await el('hasard').declencher('click');
  });
});
