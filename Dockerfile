# APPVendas — API .NET 8 + Angular 17 (SPA em wwwroot)
# Build na raiz do repositório (onde estão Dockerfile, vendas-app/, APPVendas.sln):
#   docker build -t appvendas .
#
# Render: "Root Directory" vazio ou apontando para esta pasta (mesma do Dockerfile).
# A pasta vendas-app/ precisa existir no Git (git add/commit/push de package.json, src/, angular.json, etc.).
#
# -------- 1) Front-end Angular (produção) --------
# Copia package.json primeiro: se faltar no repositório remoto, o erro do COPY fica explícito.
# node_modules e dist entram no .dockerignore; npm install gera dependências no build.
FROM node:20-alpine AS angular
WORKDIR /web
COPY vendas-app/package.json ./
COPY vendas-app/ ./
RUN npm install && npm run build -- --configuration=production

# -------- 2) Publicar API e copiar SPA para wwwroot --------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS publish
WORKDIR /src
COPY APPVendas.sln ./
COPY APPVendas.API/ APPVendas.API/
COPY APPVendas.Application/ APPVendas.Application/
COPY APPVendas.Domain/ APPVendas.Domain/
COPY APPVendas.Infrastructure/ APPVendas.Infrastructure/
RUN dotnet restore APPVendas.API/APPVendas.API.csproj
RUN dotnet publish APPVendas.API/APPVendas.API.csproj -c Release -o /app/publish --no-restore
COPY --from=angular /web/dist/vendas-app/browser /app/publish/wwwroot

# -------- 3) Runtime --------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "APPVendas.API.dll"]
