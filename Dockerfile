FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/HomeKitchen.Api/HomeKitchen.Api.csproj src/HomeKitchen.Api/
COPY src/HomeKitchen.Contracts/HomeKitchen.Contracts.csproj src/HomeKitchen.Contracts/
RUN dotnet restore src/HomeKitchen.Api/HomeKitchen.Api.csproj
COPY src/HomeKitchen.Api/ src/HomeKitchen.Api/
COPY src/HomeKitchen.Contracts/ src/HomeKitchen.Contracts/
RUN dotnet publish src/HomeKitchen.Api/HomeKitchen.Api.csproj -c Release --no-restore -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN install -d -o app -g app /data
COPY --from=build /publish/ .
ENV ASPNETCORE_HTTP_PORTS=8080 \
    Kitchen__DatabasePath=/data/kitchen.db
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "HomeKitchen.Api.dll"]
