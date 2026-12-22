# Contexto de build: raiz da solução
# docker build -f src/ConexaoSolidaria.Api/Dockerfile -t conexao-solidaria-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Só os .csproj primeiro, para reaproveitar o cache do restore
COPY src/ConexaoSolidaria.Contracts/ConexaoSolidaria.Contracts.csproj src/ConexaoSolidaria.Contracts/
COPY src/ConexaoSolidaria.Api/ConexaoSolidaria.Api.csproj src/ConexaoSolidaria.Api/
RUN dotnet restore src/ConexaoSolidaria.Api/ConexaoSolidaria.Api.csproj

COPY src/ConexaoSolidaria.Contracts/ src/ConexaoSolidaria.Contracts/
COPY src/ConexaoSolidaria.Api/ src/ConexaoSolidaria.Api/
RUN dotnet publish src/ConexaoSolidaria.Api/ConexaoSolidaria.Api.csproj \
    --configuration Release --no-restore --output /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "ConexaoSolidaria.Api.dll"]
