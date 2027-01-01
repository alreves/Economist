FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY Server/Economist.slnx Server/
COPY Server/Shared/Economist.Http/Economist.Http.csproj Server/Shared/Economist.Http/
COPY Server/Shared/Economist.Messaging/Economist.Messaging.csproj Server/Shared/Economist.Messaging/
COPY Server/Microservices/UserSettings/UserSettings.Api/UserSettings.Api.csproj Server/Microservices/UserSettings/UserSettings.Api/
COPY Server/Microservices/UserSettings/UserSettings.DataAccess/UserSettings.DataAccess.csproj Server/Microservices/UserSettings/UserSettings.DataAccess/
RUN dotnet restore Server/Microservices/UserSettings/UserSettings.Api/UserSettings.Api.csproj
COPY Server/Microservices/UserSettings/UserSettings.Api Server/Microservices/UserSettings/UserSettings.Api
COPY Server/Microservices/UserSettings/UserSettings.DataAccess Server/Microservices/UserSettings/UserSettings.DataAccess
COPY Server/Shared/Economist.Http Server/Shared/Economist.Http
COPY Server/Shared/Economist.Messaging Server/Shared/Economist.Messaging
RUN dotnet publish Server/Microservices/UserSettings/UserSettings.Api/UserSettings.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "UserSettings.Api.dll"]
