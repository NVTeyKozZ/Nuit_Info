
async function loadMaster() {
    try {
        const response = await fetch('./master.json');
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
    let markdown = await loadMarkdown(articleName)
    markdown = markdown.replaceAll("![image](", "![image](./resource/")

    const html = marked.parse(markdown)
    console.log(html)
    const container = document.createElement("article");
    container.innerHTML = html

    return container;
}

const data = await loadMaster()
const article = await convertMarkdownToHtml("2009-bitcoin")
document.body.appendChild( article);
