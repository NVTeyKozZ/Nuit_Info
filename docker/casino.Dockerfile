# L'easter egg casino, hébergé à part.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS construction
WORKDIR /src
COPY easteregg/casino easteregg/casino
RUN dotnet publish easteregg/casino/Casino.Server -c Release -o /app
# Les jeux Godot sont copiés s'ils ont été construits avant (CasinoGodot/construire.sh).
RUN mkdir -p /jeux && cp -r easteregg/casino/CasinoGodot/CasinoGodot.web/AppBundle/. /jeux/ 2>/dev/null || true

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update && apt-get install -y --no-install-recommends libgomp1
WORKDIR /app
COPY --from=construction /app .
COPY --from=construction /jeux /jeux
COPY articles /site/articles
COPY public/resource/master.json /site/master.json
ENV ASPNETCORE_URLS=http://+:8080 \
    Casino__Articles=/site/articles \
    Casino__Index=/site/master.json \
    Casino__Godot=/jeux \
    Casino__Modele=/models/qwen2.5-1.5b-instruct-q4_k_m.gguf
EXPOSE 8080
# Le serveur ne tourne pas en administrateur.
USER app
CMD ["dotnet", "Casino.Server.dll"]
