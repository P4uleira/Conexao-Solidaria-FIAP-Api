# Contexto de build: raiz da solução
# docker build -f src/ConexaoSolidaria.Web/Dockerfile -t conexao-solidaria-web .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Só os .csproj primeiro, para reaproveitar o cache do restore
COPY src/ConexaoSolidaria.Web/ConexaoSolidaria.Web.csproj src/ConexaoSolidaria.Web/
RUN dotnet restore src/ConexaoSolidaria.Web/ConexaoSolidaria.Web.csproj

COPY src/ConexaoSolidaria.Web/ src/ConexaoSolidaria.Web/
RUN dotnet publish src/ConexaoSolidaria.Web/ConexaoSolidaria.Web.csproj \
    --configuration Release --no-restore --output /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ConexaoSolidaria.Web.dll"]
