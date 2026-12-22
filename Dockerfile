FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Sequis.Api/Sequis.Api.csproj src/Sequis.Api/
COPY src/Sequis.Infrastructure/Sequis.Infrastructure.csproj src/Sequis.Infrastructure/
COPY src/Sequis.Application/Sequis.Application.csproj src/Sequis.Application/
COPY src/Sequis.Domain/Sequis.Domain.csproj src/Sequis.Domain/
RUN dotnet restore src/Sequis.Api/Sequis.Api.csproj

COPY src/ src/
RUN dotnet publish src/Sequis.Api/Sequis.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .
RUN mkdir -p /app/logs && chown $APP_UID /app/logs
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER $APP_UID
ENTRYPOINT ["dotnet", "Sequis.Api.dll"]
