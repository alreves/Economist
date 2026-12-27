FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Server/Economist.slnx Server/
COPY Server/Organization.Api/Organization.Api.csproj Server/Organization.Api/
COPY Server/Organization.DataAccess/Organization.DataAccess.csproj Server/Organization.DataAccess/

RUN dotnet restore Server/Organization.Api/Organization.Api.csproj

COPY Server/Organization.Api Server/Organization.Api
COPY Server/Organization.DataAccess Server/Organization.DataAccess

RUN dotnet publish Server/Organization.Api/Organization.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "Organization.Api.dll"]
