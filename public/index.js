// Le menu en haut à droite et ses petites fenêtres.
const menuButton = document.querySelector('.menu_button')
const menu = document.querySelector('.menu')

function changerMenu(ouvert) {
    menu.hidden = !ouvert
    menuButton.setAttribute('aria-expanded', String(ouvert))
}

menuButton.addEventListener('click', () => changerMenu(menu.hidden))

for (const bouton of document.querySelectorAll('[data-fenetre]')) {
    bouton.addEventListener('click', () => {
        changerMenu(false)
        document.getElementById(bouton.dataset.fenetre).showModal()
    })
}
