// Un élément de page très simplifié, suffisant pour tester sans navigateur.
export function fauxElement(proprietes = {}) {
  const ecouteurs = {};
  return {
    textContent: '',
    innerHTML: '',
    value: 0,
    max: 0,
    enfants: [],
    attributs: {},
    classList: { add() {}, remove() {} },
    setAttribute(nom, valeur) { this.attributs[nom] = valeur; },
    replaceChildren(...enfants) { this.enfants = enfants; },
    addEventListener(type, ecouteur) { ecouteurs[type] = ecouteur; },
    declencher(type, evenement = {}) { return ecouteurs[type](evenement); },
    ...proprietes,
  };
}
