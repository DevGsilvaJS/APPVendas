# APPVendas — API .NET 8 + Angular 17 (SPA em wwwroot)

# -------- 1) Angular (build produção) --------
FROM node:20-alpine AS angular
ARG APP_ROOT=.

WORKDIR /web

# Copia apenas package.json primeiro (melhor cache)
COPY ${APP_ROOT}/vendas-app/package*.json ./

# Instala dependências
RUN npm install

# Copia o restante do projeto Angular
COPY ${APP_ROOT}/vendas-app/ ./

# Build produção Angular
RUN npx ng build --configuration=production


# -------- 2) Publicar API e copiar SPA --------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS publish
ARG APP_ROOT=.

WORKDIR /src

# Copia solução e projetos
COPY ${APP_ROOT}/APPVendas.sln ./
COPY ${APP_ROOT}/APPVendas.API/ APPVendas.API/
COPY ${APP_ROOT}/APPVendas.Application/ APPVendas.Application/
COPY ${APP_ROOT}/APPVendas.Domain/ APPVendas.Domain/
COPY ${APP_ROOT}/APPVendas.Infrastructure/ APPVendas.Infrastructure/

# Restore e publish
RUN dotnet restore APPVendas.API/APPVendas.API.csproj
RUN dotnet publish APPVendas.API/APPVendas.API.csproj -c Release -o /app/publish --no-restore

# Copia build Angular para wwwroot
COPY --from=angular /web/dist/vendas-app/browser /app/publish/wwwroot


# -------- 3) Runtime --------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final

WORKDIR /app

COPY --from=publish /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

ENTRYPOINT ["dotnet", "APPVendas.API.dll"]