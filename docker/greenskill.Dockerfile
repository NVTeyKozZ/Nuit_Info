# L'atelier GreenSkill : une page statique qui distribue le skill.
FROM nginxinc/nginx-unprivileged:alpine
COPY easteregg/greenskill/index.html easteregg/greenskill/greenskill.css /usr/share/nginx/html/
COPY .claude/skills/greenskill-analyser/SKILL.md /usr/share/nginx/html/
COPY .claude/skills/greenskill-analyser/references/grille.md /usr/share/nginx/html/
COPY .claude/skills/greenskill-analyser/scripts/mesurer.sh /usr/share/nginx/html/
COPY easteregg/casino/Casino.Server/wwwroot/hauteur.js /usr/share/nginx/html/
USER nginx
EXPOSE 8080
