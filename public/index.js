let menu_button = document.querySelector('.menu_button');
let menu =  document.querySelector('.menu');
let year_left = document.querySelector('.year_left');
let year_right = document.querySelector('.year_right');
let year_slider = document.querySelector('#year_slider');

function menu_change_state(obj) {
    if (obj.getAttribute('style') == 'display: block;') {
        obj.setAttribute('style', "display: none");
    } else {
        obj.setAttribute('style', 'display: block;');
    }
}

menu_button.addEventListener("click", function () {menu_change_state(menu)})


console.log(year_left)

function slider_left(slider) {
    let slider_value = parseInt(slider.value);
    slider.value = slider_value -1;
    fire_event(slider);
}
function slider_right(slider) {
    let slider_value = parseInt(slider.value);
    slider.value = slider_value +1;
    fire_event(slider);
    
}
function fire_event(slider) {
    slider.dispatchEvent(new Event("change"));
}

year_left.addEventListener('click', function() { slider_left(year_slider)})
year_right.addEventListener('click', function() { slider_right(year_slider)})