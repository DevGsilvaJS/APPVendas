# APPVendas — API .NET 8 + Angular 17 (SPA em wwwroot)
#
# APP_ROOT = pasta dentro do contexto onde estão vendas-app/, APPVendas.sln e os .csproj.
#   • Repo Git com tudo na raiz (como neste projeto): APP_ROOT=.  (padrão)
#   • Repo com subpasta: ex. myrepo/APPVendas/... → build:  docker build --build-arg APP_ROOT=APPVendas .
#   • Render: Advanced → Docker Build Arg  APP_ROOT = APPVendas  (sem barra no fim)
#     e Root Directory vazio (contexto = raiz do repositório).
#
# Se o erro for "package.json not found": (1) vendas-app precisa estar no Git; (2) ajuste APP_ROOT.
#
# -------- 1) Angular (produção) --------
FROM node:20-alpine AS angular
ARG APP_ROOT=.
WORKDIR /web
COPY ${APP_ROOT}/vendas-app/package.json ./
COPY ${APP_ROOT}/vendas-app/ ./
RUN npm install && npm run build -- --configuration=production

# -------- 2) Publicar API e copiar SPA para wwwroot --------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS publish
ARG APP_ROOT=.
WORKDIR /src
COPY ${APP_ROOT}/APPVendas.sln ./
COPY ${APP_ROOT}/APPVendas.API/ APPVendas.API/
COPY ${APP_ROOT}/APPVendas.Application/ APPVendas.Application/
COPY ${APP_ROOT}/APPVendas.Domain/ APPVendas.Domain/
COPY ${APP_ROOT}/APPVendas.Infrastructure/ APPVendas.Infrastructure/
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
