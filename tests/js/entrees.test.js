// La frise face à des fichiers lisibles mais mal remplis.
import { beforeEach, describe, expect, it } from 'vitest';
import { charger, el, installer, SITE } from './faux-site.js';

beforeEach(installer);

const MASTER = './resource/master.json';
const LICENCES = './resource/licences.json';
const PASSAGES = './resource/passages.json';
const chercher = async (mot) => {
  el('recherche').value = mot;
  await el('recherche').declencher('input');
  return el('resultats').enfants.map((l) => l.enfants[0]?.textContent ?? l.textContent);
};

describe('entrées invalides', () => {
  it.each([[[]], ['du texte'], [42], [null]])("annonce une panne quand l'index vaut %j", async (index) => {
    await charger({ [MASTER]: index });

    expect(el('article').enfants[0].textContent).toContain('Impossible de charger la frise');
  });

  it('écarte les entrées abîmées et complète les autres', async () => {
    await charger({
      ...SITE,
      [MASTER]: { vide: null, texte: 'oups', liste: [], a: { date: '2007-01-01', tags: 'ia' }, b: { titre: 'B', date: '2009-01-01', tags: ['Ia', 7] } },
    });

    expect([el('debut').textContent, el('fin').textContent]).toEqual(['2007', '2009']);
    expect(await chercher('ia')).toEqual(['B (2009)']);
  });

  it('affiche une frise vide sans planter', async () => {
    await charger({ [MASTER]: {} });

    expect(el('fin').textContent).toBe('');
  });

  it('ignore les portes sans titre ou sans adresse', async () => {
    await charger({
      ...SITE,
      [PASSAGES]: [null, { titre: 'Sans adresse', tags: ['cave'] }, { url: 'http://x/', tags: ['cave'] }, { titre: 'Cave', url: 'http://x/', tags: ['cave', null] }],
      'http://x/': '',
    });

    expect(await chercher('cave')).toHaveLength(1);
  });

  it.each([[{}], ['du texte']])('tient bon quand la liste des portes vaut %j', async (portes) => {
    await charger({ ...SITE, [PASSAGES]: portes });

    expect(el('annee').textContent).toBe('2007');
  });

  it('tolère des crédits mal formés', async () => {
    await charger({ ...SITE, [LICENCES]: [null, { mentions: 'pas une liste' }, { titre: 'Photo', mentions: ['moi'] }] });

    expect(el('liste_licences').enfants).toHaveLength(2);
  });
});
