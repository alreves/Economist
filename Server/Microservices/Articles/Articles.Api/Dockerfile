FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY Server/Economist.slnx Server/
COPY Server/Shared/Economist.Http/Economist.Http.csproj Server/Shared/Economist.Http/
COPY Server/Shared/Economist.Messaging/Economist.Messaging.csproj Server/Shared/Economist.Messaging/
COPY Server/Microservices/Articles/Articles.Api/Articles.Api.csproj Server/Microservices/Articles/Articles.Api/
COPY Server/Microservices/Articles/Articles.DataAccess/Articles.DataAccess.csproj Server/Microservices/Articles/Articles.DataAccess/
RUN dotnet restore Server/Microservices/Articles/Articles.Api/Articles.Api.csproj
COPY Server/Microservices/Articles/Articles.Api Server/Microservices/Articles/Articles.Api
COPY Server/Microservices/Articles/Articles.DataAccess Server/Microservices/Articles/Articles.DataAccess
COPY Server/Shared/Economist.Http Server/Shared/Economist.Http
COPY Server/Shared/Economist.Messaging Server/Shared/Economist.Messaging
RUN dotnet publish Server/Microservices/Articles/Articles.Api/Articles.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Articles.Api.dll"]
