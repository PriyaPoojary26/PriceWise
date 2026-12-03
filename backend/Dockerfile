# Multi-stage build: the large SDK image compiles, the small ASP.NET runtime image runs.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, in its own layer, so package downloads are cached between builds.
COPY Directory.Build.props ./
COPY src/PriceWise.Domain/PriceWise.Domain.csproj src/PriceWise.Domain/
COPY src/PriceWise.Application/PriceWise.Application.csproj src/PriceWise.Application/
COPY src/PriceWise.Infrastructure/PriceWise.Infrastructure.csproj src/PriceWise.Infrastructure/
COPY src/PriceWise.Api/PriceWise.Api.csproj src/PriceWise.Api/
RUN dotnet restore src/PriceWise.Api/PriceWise.Api.csproj

COPY src/ src/
RUN dotnet publish src/PriceWise.Api/PriceWise.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "PriceWise.Api.dll"]
