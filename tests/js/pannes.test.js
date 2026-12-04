// La frise quand quelque chose ne répond pas.
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { appelsVers, attendre, charger, el, installer, monde, SITE, surFenetre } from './faux-site.js';

beforeEach(installer);

const MASTER = './resource/master.json';
const LICENCES = './resource/licences.json';
const PASSAGES = './resource/passages.json';
const textes = () => el('article').enfants.map((e) => e.textContent);
const reessayer = () => el('article').enfants[1].declencher('click');

describe('pannes du serveur', () => {
  it('réessaie après une coupure courte, sans rien dire au visiteur', async () => {
    monde.pannes.set(MASTER, 2);

    await charger(SITE);

    expect(el('annee').textContent).toBe('2007');
    expect(appelsVers(MASTER)).toBe(3);
    expect(monde.delais).toEqual(expect.arrayContaining([500, 1500]));
  });

  it("n'insiste pas pour un fichier absent", async () => {
    await charger({ [MASTER]: SITE[MASTER] });

    expect(appelsVers('./resource/a.md')).toBe(1);
    expect(el('article').innerHTML).toContain('Article introuvable');
  });

  it("annonce la panne de l'index et repart avec « Réessayer »", async () => {
    monde.codes.set(MASTER, 503);
    await charger(SITE, '#c');

    expect(textes()).toEqual(['Impossible de charger la frise. Le serveur ne répond peut-être plus.', 'Réessayer']);
    expect(el('article').enfants[0].attributs.role).toBe('alert');
    // Les boutons de la frise n'effacent pas le message.
    await el('apres').declencher('click');
    expect(textes()).toHaveLength(2);

    monde.codes.clear();
    await Promise.all([reessayer(), reessayer()]);

    // Le double clic ne lit l'index qu'une fois, et l'adresse demandée est respectée.
    expect(appelsVers(MASTER)).toBe(4);
    expect(el('annee').textContent).toBe('2031');
    expect(el('position').textContent).toBe('3 / 3');
  });

  it("annonce la panne d'un article et le relit à la demande", async () => {
    monde.pannes.set('./resource/a.md', 3);
    await charger(SITE);

    expect(textes()[0]).toContain('Impossible de charger cet article');
    await reessayer();

    expect(el('article').innerHTML).toContain('premier');
  });

  it('garde les articles déjà lus quand le serveur tombe', async () => {
    await charger(SITE);
    await el('apres').declencher('click');
    monde.pannes.set('./resource/a.md', Infinity);

    await el('avant').declencher('click');

    expect(el('article').innerHTML).toContain('premier');
    expect(appelsVers('./resource/a.md')).toBe(1);
  });

  it('signale des crédits indisponibles, puis les relit à la demande', async () => {
    monde.pannes.set(LICENCES, 3);
    await charger({ ...SITE, [LICENCES]: [{ titre: 'Porte', mentions: ['SCP'] }] });

    const [message, bouton] = el('liste_licences').enfants[0].enfants;
    expect(message.textContent).toBe('Crédits indisponibles pour le moment.');
    await bouton.declencher('click');

    expect(el('liste_licences').enfants[0].innerHTML).toBe('<strong>Porte</strong> : SCP');
  });

  it("survit à une adresse mal recopiée", async () => {
    await charger(SITE, '#%');

    expect(el('annee').textContent).toBe('2007');
  });
});

describe('bibliothèques marked et DOMPurify absentes', () => {
  const PIEGE = { ...SITE, './resource/a.md': '<img onerror=x>', [LICENCES]: [{ titre: 'Porte', mentions: ['<b>SCP</b>'] }] };
  const sans = () => {
    vi.stubGlobal('marked', undefined);
    vi.stubGlobal('DOMPurify', undefined);
  };
  const arrivent = () => {
    vi.stubGlobal('marked', { parse: (texte) => `<p>${texte}</p>` });
    vi.stubGlobal('DOMPurify', { sanitize: () => 'propre' });
  };

  it("affiche du texte brut, jamais interprété comme du HTML", async () => {
    sans();

    await charger(PIEGE);

    const [message, , texte] = el('article').enfants;
    expect(message.textContent).toBe('Mise en forme indisponible : voici le texte brut.');
    expect([texte.textContent, texte.className]).toEqual(['<img onerror=x>', 'texte-brut']);
    expect(el('article').innerHTML).toBe('');
    const credit = el('liste_licences').enfants[0];
    expect([credit.textContent, credit.innerHTML]).toEqual(['Porte : <b>SCP</b>', '']);
  });

  it('refuse de convertir quand il manque seulement le nettoyeur', async () => {
    vi.stubGlobal('DOMPurify', undefined);

    await charger(PIEGE);

    expect(el('article').innerHTML).toBe('');
  });

  it('redemande avec « Réessayer » la bibliothèque manquante, empreinte comprise', async () => {
    vi.stubGlobal('DOMPurify', undefined);
    monde.scripts = ['marked', 'DOMPurify'].map((nom) => ({ dataset: { bibliotheque: nom }, src: `https://cdn/${nom}.js`, integrity: `sha384-${nom}` }));
    monde.retenus.add(5000);
    await charger(PIEGE);

    const echec = reessayer();
    expect(monde.ajoutes.map((s) => [s.src, s.integrity, s.crossOrigin])).toEqual([['https://cdn/DOMPurify.js', 'sha384-DOMPurify', 'anonymous']]);
    monde.ajoutes[0].declencher('error');
    await echec;
    expect(el('article').innerHTML).toBe('');

    const succes = reessayer();
    arrivent();
    monde.ajoutes[1].declencher('load');
    await succes;

    expect(el('article').innerHTML).toBe('propre');
    expect(el('liste_licences').enfants[0].innerHTML).toBe('propre');
  });

  it('attend la fin du chargement de la page avant de renoncer', async () => {
    sans();
    document.readyState = 'loading';
    monde.retenus.add(3000);
    const chargement = charger(PIEGE);
    await vi.waitFor(() => expect(monde.delais.filter((d) => d === 3000)).toHaveLength(2), { interval: 1 });

    arrivent();
    await surFenetre('load');
    await chargement;

    expect(el('article').innerHTML).toBe('propre');
  });

  it('remet en forme la page quand elles arrivent en retard', async () => {
    sans();
    document.readyState = 'loading';
    await charger(PIEGE);
    expect(el('article').enfants).toHaveLength(3);

    // La page a fini de charger sans elles : rien ne change.
    await surFenetre('load');
    expect(el('article').innerHTML).toBe('');

    arrivent();
    await surFenetre('load');
    expect(el('article').innerHTML).toBe('propre');
    expect(el('liste_licences').enfants[0].innerHTML).toBe('propre');

    // Tout est déjà en forme : aucune nouvelle lecture.
    const avant = monde.appels.length;
    await surFenetre('load');
    expect(monde.appels).toHaveLength(avant);
  });
});

describe('portes éteintes puis rallumées', () => {
  const PORTES = {
    ...SITE,
    [PASSAGES]: [{ titre: 'Cave', url: 'http://x/', date: '2008-01-01', tags: ['cave'] }],
    'http://x/': '',
  };
  const tic = () => monde.tic();

  it('ajoute la carte quand le serveur revient, sans déplacer le visiteur', async () => {
    monde.pannes.set('http://x/', 1);
    await charger(PORTES);
    await el('apres').declencher('click');
    expect(el('position').textContent).toBe('2 / 3');

    await tic();

    expect(el('annee').textContent).toBe('2009');
    expect(el('position').textContent).toBe('3 / 4');
    expect(el('speciale').hidden).toBe(false);
    await tic();
    expect(el('position').textContent).toBe('3 / 4');
  });

  it('retire la carte quand le serveur s’éteint', async () => {
    await charger(PORTES);
    monde.pannes.set('http://x/', Infinity);

    await tic();

    expect(el('position').textContent).toBe('1 / 3');
    expect(el('speciale').hidden).toBe(true);
  });

  it('laisse en place la carte regardée, jusqu’à ce que le visiteur la quitte', async () => {
    await charger(PORTES);
    await el('speciale').declencher('click');
    monde.pannes.set('http://x/', Infinity);

    await tic();
    expect(el('position').textContent).toBe('★ 2 / 4');

    await el('apres').declencher('click');
    await tic();
    expect(el('position').textContent).toBe('2 / 3');
  });

  it('relit la liste des portes si elle était en panne', async () => {
    monde.pannes.set(PASSAGES, 3);
    await charger(PORTES);
    expect(el('position').textContent).toBe('1 / 3');

    await tic();

    expect(el('position').textContent).toBe('1 / 4');
  });

  it("vérifie au retour du réseau ou de l'onglet, jamais quand l'onglet est caché", async () => {
    await charger(PORTES);
    const frappes = () => appelsVers('http://x/');

    document.visibilityState = 'hidden';
    await tic();
    await monde.document.visibilitychange();
    expect(frappes()).toBe(1);

    document.visibilityState = 'visible';
    await monde.document.visibilitychange();
    await surFenetre('online');
    expect(frappes()).toBe(3);
  });

  it("relance tout seul la frise quand l'index était en panne", async () => {
    monde.pannes.set(MASTER, 3);
    await charger(PORTES);

    await surFenetre('online');
    await attendre();

    expect(el('position').textContent).toBe('1 / 4');
  });
});
