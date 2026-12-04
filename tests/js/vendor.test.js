import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

// Les bibliothèques sont copiées dans le site : il marche sans accès à un CDN.
const lire = (chemin) => readFileSync(new URL(`../../public/${chemin}`, import.meta.url));
const scripts = [...lire('index.html').toString().matchAll(/<script[^>]*\ssrc="([^"]+)"[^>]*>/g)];

describe('bibliothèques servies avec le site', () => {
  it('ne charge aucun script depuis un autre serveur', () => {
    expect(scripts.map(([, src]) => src).filter((src) => src.includes('//'))).toEqual([]);
  });

  it.each(['vendor/marked.umd.js', 'vendor/purify.min.js'])('%s correspond à son empreinte', (src) => {
    const [balise] = scripts.find(([, adresse]) => adresse === src);
    const empreinte = createHash('sha384').update(lire(src)).digest('base64');

    expect(balise).toContain(`integrity="sha384-${empreinte}"`);
  });
});
