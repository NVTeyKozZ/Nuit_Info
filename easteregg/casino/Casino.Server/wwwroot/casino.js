// Pont entre la page Blazor et le jeu Godot affiché dans l'iframe (même origine).
window.casino = (() => {
    let dernier = null;
    const cadre = () => document.getElementById('godot');
    const transmettre = () => dernier && cadre()?.contentWindow?.postMessage(dernier, location.origin);
    window.addEventListener('message', (e) => {
        if (e.origin === location.origin && e.source === cadre()?.contentWindow && e.data?.type === 'casino-pret') transmettre();
    });
    return {
        envoyer(etat) { dernier = etat; transmettre(); }
    };
})();
