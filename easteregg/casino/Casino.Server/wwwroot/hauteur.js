// Quand la page est affichée dans une carte de la frise, elle annonce sa hauteur pour que la carte
// s'agrandisse : plus de barre de défilement. Utilisé par le casino et les deux pages annexes.
(() => {
    if (window.parent === window || !document.referrer) return;
    const frise = new URL(document.referrer).origin;
    // Permet à chaque page d'adapter son style quand elle est dans une carte.
    document.documentElement.classList.add('integre');
    const annoncer = () => window.parent.postMessage(
        { type: 'hauteur', hauteur: Math.ceil(document.documentElement.getBoundingClientRect().height) }, frise);
    new ResizeObserver(annoncer).observe(document.body);
    annoncer();
})();
