let menu_button = document.querySelector('.menu_button')
let menu =  document.querySelector('.menu')

function menu_change_state(obj) {
    if (obj.getAttribute('style') == 'display: block;') {
        obj.setAttribute('style', "display: none")
    } else {
        obj.setAttribute('style', 'display: block;')
    }
}

menu_button.addEventListener("click", function () {menu_change_state(menu)})