# Construit le noyau, puis le fait tourner dans une machine simulée par QEMU.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS construction
# make et gcc : Cosmos compile le chargeur de démarrage Limine pendant la construction.
RUN apt-get update && apt-get install -y --no-install-recommends curl unzip xz-utils make gcc libc6-dev
ENV PATH="$PATH:/root/.dotnet/tools"
RUN dotnet tool install -g Cosmos.Tools --version 3.0.99
# Cosmos télécharge ses outils par l'API de GitHub, limitée en nombre d'appels : un second essai, et un
# jeton facultatif (secret de construction, jamais gardé dans l'image) pour les machines partagées.
RUN --mount=type=secret,id=github_token \
    GITHUB_TOKEN="$(cat /run/secrets/github_token 2>/dev/null)"; export GITHUB_TOKEN; \
    cosmos install --auto || { sleep 60; cosmos install --auto; }
WORKDIR /src
COPY public public
# public/resource contient des liens symboliques vers articles/.
COPY articles articles
COPY baremetal baremetal
RUN cd baremetal/SiteOS && cosmos build -a x64 -c Release

FROM debian:trixie-slim
RUN apt-get update && apt-get install -y --no-install-recommends qemu-system-x86
COPY --from=construction /src/baremetal/SiteOS/output-x64/SiteOS.iso /SiteOS.iso
COPY docker/demarrer-siteos.sh /demarrer.sh
COPY docker/sante-siteos.sh /sante-siteos.sh
# QEMU n'a pas besoin d'être administrateur. Pour KVM : ajouter le groupe kvm de la machine hôte.
RUN useradd --system --no-create-home siteos
USER siteos
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=10s --start-period=180s CMD ["bash", "/sante-siteos.sh"]
CMD ["sh", "/demarrer.sh"]
