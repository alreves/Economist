FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Server/Economist.slnx Server/
COPY Server/UserSettings.Api/UserSettings.Api.csproj Server/UserSettings.Api/
COPY Server/UserSettings.DataAccess/UserSettings.DataAccess.csproj Server/UserSettings.DataAccess/
RUN dotnet restore Server/UserSettings.Api/UserSettings.Api.csproj
COPY Server/UserSettings.Api Server/UserSettings.Api
COPY Server/UserSettings.DataAccess Server/UserSettings.DataAccess
RUN dotnet publish Server/UserSettings.Api/UserSettings.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "UserSettings.Api.dll"]
