// Affiche les inventions une par une, dans l'ordre des dates.

async function lire(chemin, format) {
    try {
        const response = await fetch(chemin);
        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }
        return await response[format]();
    }
    catch (err) {
        console.error(err);
    }
}

const loadMaster = () => lire('./resource/master.json', 'json');
const loadMarkdown = (name) => lire(`./resource/${name}.md`, 'text');

// Les noms des articles, du plus ancien au plus récent. Sans fichier .md, pas d'affichage.
function trierParDate(data) {
    return Object.keys(data)
        .filter((nom) => !data[nom].url)
        .sort((a, b) => String(data[a].date).localeCompare(String(data[b].date)));
}

const annee = (article) => String(article?.date ?? '????').slice(0, 4);

// Les noms des articles qui partagent au moins un mot-clé.
function findArticles(data, tags) {
    const voulus = new Set(tags.map((tag) => tag.toLowerCase()));
    return Object.keys(data).filter((nom) => (data[nom].tags ?? []).some((tag) => voulus.has(tag.toLowerCase())));
}

async function convertMarkdownToHtml(articleName) {
    let markdown = await loadMarkdown(articleName) ?? "# Article introuvable";
    markdown = markdown.replaceAll("![image](", "![image](./resource/");

    // Le HTML issu d'un article est nettoyé : il ne doit pas pouvoir exécuter de script.
    return DOMPurify.sanitize(marked.parse(markdown));
}

const element = (id) => document.getElementById(id);

function creer(balise, texte) {
    const noeud = document.createElement(balise);
    noeud.textContent = texte;
    return noeud;
}

// La fenêtre « Licences » est remplie avec ce que déclarent les .json (voir gen.py).
async function montrerLicences() {
    const licences = await lire('./resource/licences.json', 'json') ?? [];
    const lignes = licences.map(({ titre, mentions }) => {
        const ligne = creer("li", "");
        // Un crédit peut contenir un lien : on garde le HTML, une fois nettoyé.
        ligne.innerHTML = DOMPurify.sanitize(`<strong>${titre}</strong> : ${mentions.join(" ; ")}`);
        return ligne;
    });
    element("liste_licences").replaceChildren(...(lignes.length ? lignes : [creer("li", "Aucun crédit déclaré.")]));
}

await montrerLicences();
// Sans majuscules, sans accents et sans le # : « Réseau » et « #reseau » se valent.
const simplifier = (mot) => String(mot).trim().replace(/^#/, "").normalize("NFD").replace(/\p{Diacritic}/gu, "").toLowerCase();

// Une copie : les cartes spéciales viendront s'y ajouter sans modifier l'index lu.
const articles = { ...await loadMaster() };
const noms = trierParDate(articles);
const slider = element("year_slider");
let courant = 0;
let demande = 0;

// Les .json disent « localhost ». Pour un visiteur venu d'une autre machine, c'est celle qui sert la frise.
function adresseDePorte(adresse) {
    if (!location.hostname) return adresse; // page ouverte sans serveur
    return adresse?.replace(/^(https?:\/\/)localhost(?=[:/]|$)/, `$1${location.hostname}`);
}

const declares = await lire('./resource/passages.json', 'json') ?? [];
const passages = declares.map((passage) => ({ ...passage, url: adresseDePorte(passage.url) }));
const motsDesArticles = new Map();
for (const nom of noms) {
    for (const tag of articles[nom].tags ?? []) motsDesArticles.set(simplifier(tag), tag);
}
element("liste_tags").replaceChildren(...[...motsDesArticles.values()].sort((a, b) => a.localeCompare(b)).map((tag) => {
    const option = creer("option", "");
    option.value = tag;
    return option;
}));

function boutonArticle(nom) {
    const bouton = creer("button", `${articles[nom].titre} (${annee(articles[nom])})`);
    bouton.type = "button";
    bouton.addEventListener("click", () => afficher(noms.indexOf(nom)));
    return bouton;
}

// Un easter egg ne se révèle qu'avec un de ses mots exacts, qu'aucun article n'utilise.
function trouverPassages(mot) {
    if (motsDesArticles.has(mot)) return [];
    return passages.filter((passage) => (passage.tags ?? []).some((tag) => simplifier(tag) === mot));
}

// Une porte n'est proposée que si le serveur derrière elle répond.
async function serveurActif(adresse) {
    try {
        // « no-cors » : on veut seulement savoir si quelqu'un répond, pas lire la réponse.
        await fetch(adresse, { mode: "no-cors", cache: "no-store", signal: AbortSignal.timeout(2000) });
        return true;
    }
    catch {
        return false;
    }
}

// Les portes déjà ouvertes sont notées dans le navigateur du visiteur.
function lireCarnet() {
    try {
        return new Set(JSON.parse(localStorage.getItem("portes") ?? "[]"));
    }
    catch {
        return new Set(); // navigation privée ou carnet abîmé : on repart de zéro
    }
}

const ouvertes = lireCarnet();

function garderCarnet() {
    try {
        localStorage.setItem("portes", JSON.stringify([...ouvertes]));
    }
    catch {
        // sans stockage, le carnet dure le temps de la visite
    }
}

function lienPorte(adresse, texte) {
    const lien = creer("a", texte);
    lien.href = adresse;
    lien.target = "_blank";
    lien.rel = "noopener";
    return lien;
}

// Une porte déjà ouverte : un lien si son serveur répond. Sans réponse connue, on est en train de frapper.
function ligneCarnet(passage, repond) {
    let porte = creer("span", `${passage.titre} (on frappe…)`);
    if (repond === true) porte = lienPorte(passage.url, `🚪 ${passage.titre}`);
    if (repond === false) porte = creer("span", `${passage.titre} (porte fermée pour le moment)`);
    const ligne = creer("li", "");
    ligne.replaceChildren(porte, creer("p", passage.indice || "Aucun indice ici."));
    return ligne;
}

// « actives » : les portes dont le serveur répond, absent tant qu'on ne le sait pas.
function dessinerCarnet(trouvees, actives) {
    element("compte").textContent = `${trouvees.length} / ${passages.length} portes ouvertes`;
    const lignes = trouvees.map((passage) => ligneCarnet(passage, actives?.has(passage)));
    if (trouvees.length === passages.length) {
        lignes.push(creer("li", "🏆 Toutes les portes sont ouvertes. La frise n'a plus de secret… ou presque."));
    }
    element("indices").replaceChildren(...lignes);
    // Les portes pas encore découvertes restent secrètes : on dit seulement combien répondent.
    const cachees = [...actives ?? []].filter((passage) => !ouvertes.has(passage.titre)).length;
    const pluriel = cachees > 1 ? "s" : "";
    element("restantes").textContent = cachees ? `${cachees} porte${pluriel} active${pluriel} à découvrir.` : "";
}

let carnetEnCours = 0;

async function montrerCarnet() {
    const numero = ++carnetEnCours;
    const trouvees = passages.filter((passage) => ouvertes.has(passage.titre));
    element("carnet").hidden = trouvees.length === 0;
    dessinerCarnet(trouvees);
    // Carnet vide : on ne frappe à aucune porte.
    if (trouvees.length === 0) return;
    const reponses = await Promise.all(passages.map((passage) => serveurActif(passage.url)));
    // Le carnet a pu changer (nouvelle porte, effacement) pendant qu'on frappait.
    if (numero !== carnetEnCours) return;
    dessinerCarnet(trouvees, new Set(passages.filter((_, i) => reponses[i])));
}

async function noterPorte(titre) {
    ouvertes.add(titre);
    garderCarnet();
    await montrerCarnet();
}

function cartePassage(passage) {
    const lien = lienPorte(passage.url, `🚪 Passage secret : ${passage.titre}`);
    lien.addEventListener("click", async () => {
        await noterPorte(passage.titre);
    });
    const carte = creer("li", "");
    carte.className = "carte";
    carte.replaceChildren(lien, creer("p", passage.description ?? ""));
    return carte;
}

function montrerResultats(lignes) {
    element("resultats").replaceChildren(...(lignes.length ? lignes : [creer("li", "Rien sous ce mot-clé.")]));
}

let rechercheEnCours = 0;

async function chercher(saisie) {
    const numero = ++rechercheEnCours;
    const mot = simplifier(saisie);
    if (!mot) {
        element("resultats").replaceChildren();
        return;
    }
    const lignes = noms
        .filter((nom) => (articles[nom].tags ?? []).some((tag) => simplifier(tag).startsWith(mot)))
        .map((nom) => {
            const ligne = creer("li", "");
            ligne.replaceChildren(boutonArticle(nom));
            return ligne;
        });
    const portes = trouverPassages(mot);
    if (portes.length === 0) {
        montrerResultats(lignes);
        return;
    }
    element("resultats").replaceChildren(...lignes);
    const actives = await Promise.all(portes.map((porte) => serveurActif(porte.url)));
    // La saisie a pu changer pendant qu'on frappait à la porte.
    if (numero !== rechercheEnCours) return;
    montrerResultats([...lignes, ...portes.filter((_, i) => actives[i]).map(cartePassage)]);
}

function montrerEtiquettes(nom) {
    const tags = articles[nom]?.tags ?? [];
    element("etiquettes").replaceChildren(...tags.map((tag) => {
        // Cliquer sur un mot-clé lance la recherche.
        const bouton = creer("button", `#${tag}`);
        bouton.type = "button";
        bouton.addEventListener("click", async () => {
            element("recherche").value = tag;
            await chercher(tag);
        });
        const ligne = creer("li", "");
        ligne.replaceChildren(bouton);
        return ligne;
    }));

    const proches = findArticles(articles, tags).filter((autre) => autre !== nom && noms.includes(autre));
    const boutons = proches.map(boutonArticle);
    element("voir_aussi").replaceChildren(...(boutons.length ? [creer("strong", "Voir aussi :"), ...boutons] : []));
}

// Le texte sous le curseur ; les cartes spéciales sont marquées d'une étoile.
function ecrirePosition() {
    const etoile = articles[noms[courant]]?.porte ? "★ " : "";
    element("position").textContent = `${etoile}${courant + 1} / ${noms.length}`;
}

// L'easter egg affiché dans la carte, avec une sortie de secours vers un onglet à lui.
function vueSurPassage(passage) {
    const vue = creer("iframe", "");
    vue.src = passage.url;
    vue.title = passage.titre;
    vue.className = "porte-ouverte";
    const secours = creer("p", "");
    secours.replaceChildren(lienPorte(passage.url, "Ouvrir en grand dans un nouvel onglet ↗"));
    return [vue, secours];
}

// Une carte spéciale : un easter egg rencontré dans la frise. On la retourne pour ouvrir la porte.
function montrerCarte(bloc, passage) {
    const titre = creer("h1", `🃏 Carte spéciale : ${passage.titre}`);
    const retourner = creer("button", "Retourner la carte");
    retourner.type = "button";
    retourner.className = "dos-carte";
    retourner.addEventListener("click", async () => {
        bloc.replaceChildren(titre, creer("p", passage.description ?? ""), ...vueSurPassage(passage));
        await noterPorte(passage.titre);
    });
    bloc.innerHTML = "";
    bloc.replaceChildren(titre, creer("p", "Un passage s'est glissé entre deux inventions…"), retourner);
}

async function afficher(i) {
    if (noms.length === 0) {
        element("article").textContent = "La frise est vide pour le moment.";
        return;
    }
    // On tourne en rond : après la dernière invention revient la première.
    courant = (i + noms.length) % noms.length;
    const nom = noms[courant];
    const numero = ++demande;
    const passage = articles[nom].porte;
    const html = passage ? null : await convertMarkdownToHtml(nom);
    // Si le curseur a bougé entre-temps, cette réponse est périmée.
    if (numero !== demande) return;

    const bloc = element("article");
    if (passage) montrerCarte(bloc, passage);
    else bloc.innerHTML = html;
    bloc.classList.remove("tourne");
    void bloc.offsetWidth; // relance l'animation
    bloc.classList.add("tourne");

    slider.value = courant;
    element("annee").textContent = annee(articles[nom]);
    ecrirePosition();
    montrerEtiquettes(nom);
    history.replaceState(null, "", `#${encodeURIComponent(nom)}`);
}

// Le curseur couvre exactement ce que la frise contient.
function reglerFrise() {
    slider.max = Math.max(noms.length - 1, 0);
    element("debut").textContent = noms.length ? annee(articles[noms[0]]) : "";
    element("fin").textContent = noms.length ? annee(articles[noms.at(-1)]) : "";
}

// Glisse dans la frise une carte spéciale pour chaque easter egg dont le serveur répond.
async function ajouterCartes(demandee) {
    const reponses = await Promise.all(passages.map((passage) => serveurActif(passage.url)));
    const actives = passages.filter((_, i) => reponses[i]);
    if (actives.length === 0) return;
    const actuel = noms[courant];
    for (const passage of actives) {
        const cle = `porte:${passage.titre}`;
        articles[cle] = { titre: passage.titre, date: passage.date, tags: [], porte: passage };
        noms.push(cle);
    }
    noms.sort((a, b) => String(articles[a].date).localeCompare(String(articles[b].date)));
    // On reste sur ce que le visiteur regardait.
    courant = Math.max(noms.indexOf(actuel), 0);
    reglerFrise();
    slider.value = courant;
    ecrirePosition();
    element("speciale").hidden = false;
    if (noms.includes(demandee)) await afficher(noms.indexOf(demandee));
}

reglerFrise();

element("oublier").addEventListener("click", async () => {
    ouvertes.clear();
    garderCarnet();
    await montrerCarnet();
});
element("recherche").addEventListener("input", () => chercher(element("recherche").value));
element("formulaire").addEventListener("submit", (e) => e.preventDefault());
slider.addEventListener("input", () => afficher(Number(slider.value)));
element("avant").addEventListener("click", () => afficher(courant - 1));
element("apres").addEventListener("click", () => afficher(courant + 1));
// Raccourci vers la carte spéciale suivante.
element("speciale").addEventListener("click", async () => {
    const suivante = noms.findIndex((nom, i) => i > courant && articles[nom].porte);
    await afficher(suivante >= 0 ? suivante : noms.findIndex((nom) => articles[nom].porte));
});
// La roulette du temps : une autre invention au hasard.
element("hasard").addEventListener("click", () => {
    const saut = 1 + Math.floor(Math.random() * Math.max(noms.length - 1, 1));
    return afficher(courant + saut);
});
document.addEventListener("keydown", async (e) => {
    // Dans le curseur ou la recherche, les flèches gardent leur rôle habituel.
    if (e.target === slider || e.target === element("recherche")) return;
    if (e.key === "ArrowLeft") await afficher(courant - 1);
    if (e.key === "ArrowRight") await afficher(courant + 1);
});

// Un lien avec #nom-de-l-article ouvre directement le bon.
const demandee = decodeURIComponent(location.hash.slice(1));
// En parallèle : une porte lente à répondre ne retarde pas la frise.
await Promise.all([afficher(Math.max(noms.indexOf(demandee), 0)), ajouterCartes(demandee), montrerCarnet()]);
