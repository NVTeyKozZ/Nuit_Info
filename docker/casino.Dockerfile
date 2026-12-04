# L'easter egg casino, hébergé à part : jeux Godot, serveur Blazor et modèle d'IA, tout est construit ici.

# 1. Les jeux Godot, exportés pour le navigateur par 2dog.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS jeux
RUN apt-get update && apt-get install -y --no-install-recommends python3 libfontconfig1 \
    && dotnet workload install wasm-tools
WORKDIR /src
COPY easteregg/casino/CasinoGodot CasinoGodot
# Si les jeux ne se construisent pas (mémoire insuffisante), le casino fonctionne quand même en mode texte.
RUN mkdir -p /jeux && cd CasinoGodot \
    && if EMCC_CORES=4 BINARYEN_CORES=2 dotnet publish CasinoGodot.web -m:1 -p:WasmNativeDebugSymbols=false; \
       then cp -r CasinoGodot.web/AppBundle/. /jeux/; \
       else echo "ATTENTION : jeux Godot non construits, le casino sera en mode texte."; fi

# 2. Le serveur.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS serveur
WORKDIR /src
COPY easteregg/casino/Casino.Server Casino.Server
RUN dotnet publish Casino.Server -c Release -o /app

# 3. Le modèle d'IA (environ 1 Go), vérifié par son empreinte.
FROM debian:trixie-slim AS modele
RUN apt-get update && apt-get install -y --no-install-recommends ca-certificates curl \
    && curl --proto '=https' --proto-redir '=https' -fSL --retry 3 -o /modele.gguf \
       https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF/resolve/main/qwen2.5-1.5b-instruct-q4_k_m.gguf \
    && echo "6a1a2eb6d15622bf3c96857206351ba97e1af16c30d7a74ee38970e434e9407e  /modele.gguf" | sha256sum -c -

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update && apt-get install -y --no-install-recommends libgomp1
COPY --from=modele --chmod=0644 /modele.gguf /models/modele.gguf
WORKDIR /app
COPY --from=serveur /app .
COPY --from=jeux /jeux /jeux
COPY articles /site/articles
COPY public/resource/master.json /site/master.json
ENV ASPNETCORE_URLS=http://+:8080 \
    Casino__Articles=/site/articles \
    Casino__Index=/site/master.json \
    Casino__Godot=/jeux \
    Casino__Modele=/models/modele.gguf
EXPOSE 8080
# Le serveur ne tourne pas en administrateur.
USER app
# Ni curl ni wget dans cette image : bash ouvre lui-même la connexion et attend une réponse « 200 ».
HEALTHCHECK --interval=30s --timeout=10s --start-period=60s \
    CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET / HTTP/1.0\\r\\nHost: localhost\\r\\n\\r\\n' >&3 && head -n 1 <&3 | grep -q ' 200 '"]
CMD ["dotnet", "Casino.Server.dll"]
