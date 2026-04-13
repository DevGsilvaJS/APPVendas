# APPVendas — API .NET 8 + Angular 17 (SPA em wwwroot)
#
# Build (na raiz, com Dockerfile + vendas-app/ + APPVendas.sln no mesmo contexto):
#   docker build -t appvendas .
# Render: Root Directory = pasta do Dockerfile; vendas-app/ precisa estar versionada no Git.
#
# -------- 1) Angular (produção) --------
# COPY package.json antes do resto falha cedo se o front não estiver no repositório.
# .dockerignore ignora node_modules/dist; npm install resolve dependências no build.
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
