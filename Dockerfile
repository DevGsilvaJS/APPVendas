# APPVendas — API .NET 8 + Angular 17 (SPA em wwwroot)
#
# docker build -t appvendas .   (raiz: Dockerfile, vendas-app/, APPVendas.sln)
# Render: Root Directory = pasta deste Dockerfile; versionar vendas-app/ no Git.
#
# -------- 1) Angular (produção) --------
# COPY de package.json primeiro (erro claro se o front não estiver no repo).
# .dockerignore: node_modules/dist; npm install no build.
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
