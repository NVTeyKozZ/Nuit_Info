# L'easter egg des backrooms : une page statique.
FROM nginx:alpine
COPY easteregg/backroom/Page_Backroom.html /usr/share/nginx/html/index.html
COPY easteregg/backroom/Page_Backroom.css /usr/share/nginx/html/
COPY Images/2043.webp /usr/share/nginx/html/
