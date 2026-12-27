FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Server/Economist.slnx Server/
COPY Server/Api/Api.csproj Server/Api/
COPY Server/Economist.Data/Economist.Data.csproj Server/Economist.Data/
COPY Server/Economist.DataAccess/Economist.DataAccess.csproj Server/Economist.DataAccess/
COPY Server/Economist.Messaging/Economist.Messaging.csproj Server/Economist.Messaging/

RUN dotnet restore Server/Api/Api.csproj

COPY . .

RUN dotnet publish Server/Api/Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]

