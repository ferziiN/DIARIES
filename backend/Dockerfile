# ==============================================================================
# DIARIES — Backend API (.NET 11) Multi-Stage Dockerfile
# Otimizado para baixo uso de memória (Render Free 512 MB e VPS Linux).
# ==============================================================================

# Estágio 1: Restore e Build com o SDK completo do .NET 11
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copia apenas os arquivos de solução e projetos primeiro para aproveitar o cache de camadas do Docker
COPY Directory.Build.props ./
COPY Diaries.slnx ./
COPY src/Diaries.Domain/Diaries.Domain.csproj src/Diaries.Domain/
COPY src/Diaries.Application/Diaries.Application.csproj src/Diaries.Application/
COPY src/Diaries.Infrastructure/Diaries.Infrastructure.csproj src/Diaries.Infrastructure/
COPY src/Diaries.API/Diaries.API.csproj src/Diaries.API/

RUN dotnet restore src/Diaries.API/Diaries.API.csproj

# Copia o restante do código-fonte e publica em modo Release
COPY src/ src/
RUN dotnet publish src/Diaries.API/Diaries.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Estágio 2: Runtime leve (somente ASP.NET Core Runtime, sem SDK)
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

# Executa como usuário sem privilégios de root (boa prática de segurança em containers)
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Diaries.API.dll"]
