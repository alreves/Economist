FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Server/Economist.slnx Server/
COPY Server/Articles.Api/Articles.Api.csproj Server/Articles.Api/
COPY Server/Articles.DataAccess/Articles.DataAccess.csproj Server/Articles.DataAccess/
RUN dotnet restore Server/Articles.Api/Articles.Api.csproj
COPY Server/Articles.Api Server/Articles.Api
COPY Server/Articles.DataAccess Server/Articles.DataAccess
RUN dotnet publish Server/Articles.Api/Articles.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Articles.Api.dll"]
