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
const articles = await loadMaster() ?? {};
const noms = trierParDate(articles);
const slider = element("year_slider");
let courant = 0;
let demande = 0;

function montrerEtiquettes(nom) {
    const tags = articles[nom]?.tags ?? [];
    element("etiquettes").replaceChildren(...tags.map((tag) => creer("li", `#${tag}`)));

    const proches = findArticles(articles, tags).filter((autre) => autre !== nom && noms.includes(autre));
    const boutons = proches.map((autre) => {
        const bouton = creer("button", `${articles[autre].titre} (${annee(articles[autre])})`);
        bouton.type = "button";
        bouton.addEventListener("click", () => afficher(noms.indexOf(autre)));
        return bouton;
    });
    element("voir_aussi").replaceChildren(...(boutons.length ? [creer("strong", "Voir aussi :"), ...boutons] : []));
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
    const html = await convertMarkdownToHtml(nom);
    // Si le curseur a bougé entre-temps, cette réponse est périmée.
    if (numero !== demande) return;

    const bloc = element("article");
    bloc.innerHTML = html;
    bloc.classList.remove("tourne");
    void bloc.offsetWidth; // relance l'animation
    bloc.classList.add("tourne");

    slider.value = courant;
    element("annee").textContent = annee(articles[nom]);
    element("position").textContent = `${courant + 1} / ${noms.length}`;
    montrerEtiquettes(nom);
    history.replaceState(null, "", `#${encodeURIComponent(nom)}`);
}

// Le curseur couvre exactement les articles affichables.
slider.max = Math.max(noms.length - 1, 0);
element("debut").textContent = noms.length ? annee(articles[noms[0]]) : "";
element("fin").textContent = noms.length ? annee(articles[noms.at(-1)]) : "";

slider.addEventListener("input", () => afficher(Number(slider.value)));
element("avant").addEventListener("click", () => afficher(courant - 1));
element("apres").addEventListener("click", () => afficher(courant + 1));
// La roulette du temps : une autre invention au hasard.
element("hasard").addEventListener("click", () => {
    const saut = 1 + Math.floor(Math.random() * Math.max(noms.length - 1, 1));
    return afficher(courant + saut);
});
document.addEventListener("keydown", (e) => {
    if (e.target === slider) return;
    if (e.key === "ArrowLeft") afficher(courant - 1);
    if (e.key === "ArrowRight") afficher(courant + 1);
});

// Un lien avec #nom-de-l-article ouvre directement le bon.
const demandeDansLien = noms.indexOf(decodeURIComponent(location.hash.slice(1)));
await afficher(Math.max(demandeDansLien, 0));
