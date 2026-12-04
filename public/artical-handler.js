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

    return html;
}

function getArticleByIndex(articles, i) {
    return Object.keys(articles)[i];
}

async function changeArticle(i) {
    const article = getArticleByIndex(articles, i);
    const html = convertMarkdownToHtml(article)
    const block = document.querySelector("article");
    block.innerHTML = html;
}

const articles = await loadMaster();
const slider = document.getElementById("year_slider")

changeArticle()

slider.addEventListener("change", async function() {
    const sliderIndex = slider.value;
    changeArticle(sliderIndex)
});


console.log(sliderIndex);
console.log(article)
.then((html) => {
    
})