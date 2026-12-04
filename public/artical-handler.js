async function loadMaster() {
    try {
        const response = await fetch('./resource/master.json');
        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        const data = await response.json();

        for(const d of Object.values(data)) {
            console.log(d["titre"]);
        }
        return data;
    }
    catch (err) {
        console.error(err);
    }
}

function findArticles(data, tags) {
    const articles = []

    for(const article of Object.values(data)) {
        for (const tag of tags) {
            if (article["tags"].includes(tag)) {
                articles.push(article)
                console.log(article["titre"]);
                break;
            }
        }
    }

    return articles
}

async function loadMarkdown(name) {
    try {
        const response = await fetch(`./resource/${name}.md`);
        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        const data = await response.text();

        return data;
    }
    catch (err) {
        console.error(err);
    }
}

async function convertMarkdownToHtml(articleName) {
    let markdown = await loadMarkdown(articleName) ?? "# Article introuvable"
    markdown = markdown.replaceAll("![image](", "![image](./resource/")

    // Le HTML issu d'un article est nettoyé : il ne doit pas pouvoir exécuter de script.
    const html = DOMPurify.sanitize(marked.parse(markdown))

    return html;
}

function getArticleByIndex(articles, i) {
    return Object.keys(articles)[i];
}

async function changeArticle(articles, i) {
    const article = getArticleByIndex(articles, i);
    const html = await convertMarkdownToHtml(article)
    const block = document.querySelector("article");
    block.innerHTML = html;
}

const articles = await loadMaster() ?? {};
const slider = document.getElementById("year_slider")
// Le curseur couvre exactement les articles de l'index.
slider.max = Math.max(Object.keys(articles).length - 1, 0)
slider.value = 0

await changeArticle(articles, 0)

slider.addEventListener("change", async function() {
    const sliderIndex = slider.value;
    await changeArticle(articles, sliderIndex)
});
