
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

const data = await loadMaster()
findArticles(data, ["crypto"])