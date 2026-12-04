// Affiche les inventions une par une, dans l'ordre des dates.

// Les pauses avant chaque essai, en millisecondes : une coupure courte passe inaperçue.
const ATTENTES = [0, 500, 1500];
const pause = (duree) => new Promise((fini) => setTimeout(fini, duree));

// Rend le contenu, null si le fichier n'existe pas, undefined si le serveur reste en panne.
async function lire(chemin, format) {
    for (const attente of ATTENTES) {
        if (attente) await pause(attente);
        try {
            const response = await fetch(chemin, { signal: AbortSignal.timeout(8000) });
            // Inutile d'insister : le fichier n'est pas là.
            if (response.status === 404) return null;
            if (!response.ok) {
                throw new Error(`HTTP error! status: ${response.status}`);
            }
            return await response[format]();
        }
        catch (err) {
            console.error(err);
        }
    }
}

// Un fichier lisible peut quand même contenir n'importe quoi : on ne garde que ce qui a la bonne forme.
const estObjet = (valeur) => typeof valeur === 'object' && valeur !== null && !Array.isArray(valeur);
const enListe = (valeur) => Array.isArray(valeur) ? valeur : [];
const enMots = (valeur) => enListe(valeur).filter((mot) => typeof mot === 'string');

// Les entrées abîmées de l'index sont écartées ; les autres reçoivent au moins un titre et des mots-clés.
function nettoyerIndex(index) {
    return Object.fromEntries(Object.entries(index)
        .filter(([, article]) => estObjet(article))
        .map(([nom, article]) => [nom, { ...article, titre: article.titre ?? nom, tags: enMots(article.tags) }]));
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
    return Object.keys(data).filter((nom) => data[nom].tags.some((tag) => voulus.has(tag.toLowerCase())));
}

const element = (id) => document.getElementById(id);

function creer(balise, texte) {
    const noeud = document.createElement(balise);
    noeud.textContent = texte;
    return noeud;
}

function boutonReessayer(action) {
    const bouton = creer("button", "Réessayer");
    bouton.type = "button";
    bouton.addEventListener("click", action);
    return bouton;
}

// Un message annoncé aux lecteurs d'écran.
function alerte(texte) {
    const message = creer("p", texte);
    message.setAttribute("role", "alert");
    return message;
}

// Empêche de lancer deux fois en même temps la même action (double clic, retour du réseau…).
function sansDoublon(action) {
    let enCours;
    return () => {
        enCours ??= action().finally(() => { enCours = undefined; });
        return enCours;
    };
}

// marked et DOMPurify sont servis avec le site (public/vendor), mais un chargement peut quand même rater.
const bibliothequesPretes = () => Boolean(globalThis.marked && globalThis.DOMPurify);

// On les attend un peu, jamais indéfiniment : la frise passe avant la mise en forme.
async function attendreBibliotheques() {
    if (bibliothequesPretes() || document.readyState === "complete") return;
    await new Promise((fini) => {
        window.addEventListener("load", fini, { once: true });
        setTimeout(fini, 3000);
    });
}

// Redemande une bibliothèque manquante, avec la même empreinte de contrôle.
function rechargerScript(ancien) {
    return new Promise((fini) => {
        const script = creer("script", "");
        script.src = ancien.src;
        script.integrity = ancien.integrity;
        script.addEventListener("load", fini);
        script.addEventListener("error", fini);
        setTimeout(fini, 5000);
        document.head.append(script);
    });
}

async function rechargerBibliotheques() {
    const manquantes = [...document.querySelectorAll("script[data-bibliotheque]")]
        .filter((script) => !globalThis[script.dataset.bibliotheque]);
    await Promise.all(manquantes.map(rechargerScript));
}

// Sans nettoyeur, le crédit est montré en texte brut : jamais de HTML non nettoyé dans la page.
function ligneLicence({ titre, mentions }) {
    const texte = mentions.join(" ; ");
    if (!bibliothequesPretes()) return creer("li", `${titre} : ${texte}`);
    const ligne = creer("li", "");
    // Un crédit peut contenir un lien : on garde le HTML, une fois nettoyé.
    ligne.innerHTML = DOMPurify.sanitize(`<strong>${titre}</strong> : ${texte}`);
    return ligne;
}

let licencesBrutes = false;

// La fenêtre « Licences » est remplie avec ce que déclarent les .json (voir gen.py).
async function montrerLicences() {
    const licences = await lire('./resource/licences.json', 'json');
    if (licences === undefined) {
        const panne = creer("li", "");
        panne.replaceChildren(alerte("Crédits indisponibles pour le moment."), boutonReessayer(montrerLicences));
        element("liste_licences").replaceChildren(panne);
        return;
    }
    await attendreBibliotheques();
    licencesBrutes = !bibliothequesPretes();
    const lignes = enListe(licences).filter(estObjet)
        .map(({ titre, mentions }) => ligneLicence({ titre: titre ?? "Sans titre", mentions: enListe(mentions) }));
    element("liste_licences").replaceChildren(...(lignes.length ? lignes : [creer("li", "Aucun crédit déclaré.")]));
}

// Sans majuscules, sans accents et sans le # : « Réseau » et « #reseau » se valent.
const simplifier = (mot) => String(mot).trim().replace(/^#/, "").normalize("NFD").replace(/\p{Diacritic}/gu, "").toLowerCase();

// Remplis à la lecture de l'index ; les cartes spéciales viendront s'y ajouter.
const articles = {};
const noms = [];
let friseLue = false;
const slider = element("year_slider");
let courant = 0;
let demande = 0;

// Les .json disent « localhost ». Pour un visiteur venu d'une autre machine, c'est celle qui sert la frise.
function adresseDePorte(adresse) {
    if (!location.hostname) return adresse; // page ouverte sans serveur
    return adresse?.replace(/^(https?:\/\/)localhost(?=[:/]|$)/, `$1${location.hostname}`);
}

let passages = [];
let passagesLus = false;

// Faux tant que la liste des easter eggs n'a pas pu être lue.
async function chargerPassages() {
    const declares = await lire('./resource/passages.json', 'json');
    if (!declares) return false;
    // Une porte sans titre ou sans adresse ne mène nulle part.
    passages = enListe(declares)
        .filter((passage) => estObjet(passage) && typeof passage.url === "string" && passage.titre)
        .map((passage) => ({ ...passage, tags: enMots(passage.tags), url: adresseDePorte(passage.url) }));
    passagesLus = true;
    return true;
}

const motsDesArticles = new Map();

function proposerMots() {
    for (const nom of noms) {
        for (const tag of articles[nom].tags) motsDesArticles.set(simplifier(tag), tag);
    }
    element("liste_tags").replaceChildren(...[...motsDesArticles.values()].sort((a, b) => a.localeCompare(b)).map((tag) => {
        const option = creer("option", "");
        option.value = tag;
        return option;
    }));
}

function boutonArticle(nom) {
    const bouton = creer("button", `${articles[nom].titre} (${annee(articles[nom])})`);
    bouton.type = "button";
    bouton.addEventListener("click", () => afficher(noms.indexOf(nom)));
    return bouton;
}

// Un easter egg ne se révèle qu'avec un de ses mots exacts, qu'aucun article n'utilise.
function trouverPassages(mot) {
    if (motsDesArticles.has(mot)) return [];
    return passages.filter((passage) => passage.tags.some((tag) => simplifier(tag) === mot));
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

function lienPorte(adresse, texte) {
    const lien = creer("a", texte);
    lien.href = adresse;
    lien.target = "_blank";
    lien.rel = "noopener";
    return lien;
}

function cartePassage(passage) {
    const lien = lienPorte(passage.url, `🚪 Passage secret : ${passage.titre}`);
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
        .filter((nom) => articles[nom].tags.some((tag) => simplifier(tag).startsWith(mot)))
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
    const { tags } = articles[nom];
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

// La page affichée dans la carte annonce sa hauteur : la carte s'agrandit, sans barre de défilement.
let vueOuverte = null;
window.addEventListener("message", (e) => {
    // On n'écoute que l'easter egg affiché, et seulement depuis son adresse.
    if (!vueOuverte || e.source !== vueOuverte.contentWindow || e.origin !== new URL(vueOuverte.src).origin) return;
    const hauteur = Number(e.data?.type === "hauteur" ? e.data.hauteur : 0);
    // Quelques pixels de marge pour les ombres et les images qui dépassent.
    if (hauteur > 0 && hauteur < 20000) vueOuverte.style.height = `${hauteur + 8}px`;
});

// L'easter egg affiché dans la carte, avec une sortie de secours vers un onglet à lui.
function vueSurPassage(passage) {
    const vue = creer("iframe", "");
    vue.src = passage.url;
    vue.title = passage.titre;
    vue.className = "porte-ouverte";
    vueOuverte = vue;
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
    retourner.addEventListener("click", () => {
        bloc.replaceChildren(titre, creer("p", passage.description ?? ""), ...vueSurPassage(passage));
    });
    bloc.innerHTML = "";
    bloc.replaceChildren(titre, creer("p", "Une archive scellée, glissée entre deux inventions. Nous ne l'ouvrons qu'à votre demande…"), retourner);
}

// Vrai quand l'article affiché l'est sans mise en forme.
let texteBrut = false;

function montrerPanne(texte, action) {
    const bloc = element("article");
    bloc.innerHTML = "";
    bloc.replaceChildren(alerte(texte), boutonReessayer(action));
}

// Les bibliothèques sont arrivées : on refait ce qui avait été montré sans elles.
async function rafraichirMiseEnForme() {
    if (!bibliothequesPretes()) return;
    if (licencesBrutes) await montrerLicences();
    if (texteBrut) await afficher(courant);
}

// Sans les bibliothèques, le texte reste lisible. Il n'est jamais interprété comme du HTML.
function montrerTexteBrut(bloc, markdown) {
    const texte = creer("p", markdown);
    texte.className = "texte-brut";
    const reessayer = boutonReessayer(async () => {
        await rechargerBibliotheques();
        await rafraichirMiseEnForme();
    });
    bloc.innerHTML = "";
    bloc.replaceChildren(alerte("Mise en forme indisponible : voici le texte brut."), reessayer, texte);
}

// Un article déjà lu reste disponible, même si le serveur tombe ensuite.
const dejaLus = new Map();

// Lit un article et rend la fonction qui le dessinera dans la page.
async function preparerArticle(nom) {
    const lu = dejaLus.get(nom) ?? await loadMarkdown(nom);
    if (lu === undefined) {
        const reessayer = () => afficher(noms.indexOf(nom));
        return () => montrerPanne("Impossible de charger cet article. Le serveur ne répond peut-être plus.", reessayer);
    }
    if (lu !== null) dejaLus.set(nom, lu);
    const markdown = (lu ?? "# Article introuvable").replaceAll("![image](", "![image](./resource/");
    await attendreBibliotheques();
    return (bloc) => {
        if (!bibliothequesPretes()) {
            texteBrut = true;
            montrerTexteBrut(bloc, markdown);
            return;
        }
        // Le HTML issu d'un article est nettoyé : il ne doit pas pouvoir exécuter de script.
        bloc.innerHTML = DOMPurify.sanitize(marked.parse(markdown));
    };
}

async function afficher(i) {
    // Tant que l'index n'est pas lu, le message de panne reste en place.
    if (!friseLue) return;
    if (noms.length === 0) {
        element("article").textContent = "La frise est vide pour le moment.";
        return;
    }
    // On tourne en rond : après la dernière invention revient la première.
    courant = (i + noms.length) % noms.length;
    const nom = noms[courant];
    const numero = ++demande;
    const passage = articles[nom].porte;
    const dessiner = passage ? (bloc) => montrerCarte(bloc, passage) : await preparerArticle(nom);
    // Si le curseur a bougé entre-temps, cette réponse est périmée.
    if (numero !== demande) return;

    const bloc = element("article");
    texteBrut = false;
    dessiner(bloc);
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

// Ajoute une carte spéciale par easter egg dont le serveur répond, retire celles des serveurs éteints.
async function rangerCartes(actives, demandee) {
    const regardee = noms[courant];
    const voulues = new Map(actives.map((passage) => [`porte:${passage.titre}`, passage]));
    // La carte que le visiteur regarde reste en place, même si son serveur vient de s'éteindre.
    const gardes = noms.filter((nom) => !articles[nom].porte || voulues.has(nom) || nom === regardee);
    const nouvelles = [...voulues.keys()].filter((cle) => !noms.includes(cle));
    if (gardes.length === noms.length && nouvelles.length === 0) return;
    for (const cle of nouvelles) {
        const passage = voulues.get(cle);
        articles[cle] = { titre: passage.titre, date: passage.date, tags: [], porte: passage };
    }
    noms.splice(0, noms.length, ...gardes, ...nouvelles);
    noms.sort((a, b) => String(articles[a].date).localeCompare(String(articles[b].date)));
    // On reste sur ce que le visiteur regardait, sans le recharger.
    courant = Math.max(noms.indexOf(regardee), 0);
    reglerFrise();
    slider.value = courant;
    ecrirePosition();
    element("speciale").hidden = !noms.some((nom) => articles[nom].porte);
    if (nouvelles.includes(demandee)) await afficher(noms.indexOf(demandee));
}

// Frappe à toutes les portes : des serveurs ont pu s'éteindre ou se rallumer.
async function verifierPortes(demandee) {
    if (!passagesLus && !await chargerPassages()) return;
    const reponses = await Promise.all(passages.map((passage) => serveurActif(passage.url)));
    await rangerCartes(passages.filter((_, i) => reponses[i]), demandee);
}

function lireAdresse() {
    const brute = location.hash.slice(1);
    try {
        return decodeURIComponent(brute);
    }
    catch {
        return brute; // adresse mal recopiée : on ne plante pas pour autant
    }
}

// Lit l'index puis affiche la frise ; en cas d'échec, le visiteur peut réessayer.
const demarrer = sansDoublon(async () => {
    const index = await loadMaster();
    if (!estObjet(index)) {
        montrerPanne("Impossible de charger la frise. Le serveur ne répond peut-être plus.", demarrer);
        return;
    }
    Object.assign(articles, nettoyerIndex(index));
    noms.push(...trierParDate(articles));
    friseLue = true;
    proposerMots();
    reglerFrise();
    // Un lien avec #nom-de-l-article ouvre directement le bon.
    const demandee = lireAdresse();
    // En parallèle : une porte lente à répondre ne retarde pas la frise.
    await Promise.all([afficher(Math.max(noms.indexOf(demandee), 0)), verifierPortes(demandee)]);
});

// Réessaie ce qui a échoué et regarde où en sont les portes.
const surveiller = sansDoublon(() => friseLue ? verifierPortes() : demarrer());

// Un onglet caché ne frappe à aucune porte.
async function surveillerSiVisible() {
    if (document.visibilityState !== "hidden") await surveiller();
}

reglerFrise();

element("recherche").addEventListener("input", () => chercher(element("recherche").value));
element("formulaire").addEventListener("submit", (e) => e.preventDefault());
slider.addEventListener("input", () => afficher(Number(slider.value)));
element("avant").addEventListener("click", () => afficher(courant - 1));
element("apres").addEventListener("click", () => afficher(courant + 1));
// Raccourci vers la carte spéciale suivante. La version publiée sur GitHub Pages n'a pas ce bouton.
element("speciale")?.addEventListener("click", async () => {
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

// Les bibliothèques arrivées en retard remettent la page en forme.
window.addEventListener("load", rafraichirMiseEnForme);
// Le réseau revient, ou le visiteur revient sur l'onglet : on revérifie sans attendre.
window.addEventListener("online", surveillerSiVisible);
document.addEventListener("visibilitychange", surveillerSiVisible);
setInterval(surveillerSiVisible, 30000);

await Promise.all([demarrer(), montrerLicences()]);
