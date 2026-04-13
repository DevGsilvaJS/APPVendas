# APPVendas — API .NET 8 + Angular 17 (SPA em wwwroot)
# Build na raiz do repositório: docker build -t appvendas .

# -------- 1) Front-end Angular (produção) --------
# Copia o projeto inteiro (node_modules e dist entram no .dockerignore).
# npm install em vez de npm ci: evita falha se package-lock.json não estiver no repositório remoto.
FROM node:20-alpine AS angular
WORKDIR /web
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
