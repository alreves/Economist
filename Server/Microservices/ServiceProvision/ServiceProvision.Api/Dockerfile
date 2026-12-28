FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Server/Economist.slnx Server/
COPY Server/Microservices/ServiceProvision/ServiceProvision.Api/ServiceProvision.Api.csproj Server/Microservices/ServiceProvision/ServiceProvision.Api/
COPY Server/Microservices/ServiceProvision/ServiceProvision.DataAccess/ServiceProvision.DataAccess.csproj Server/Microservices/ServiceProvision/ServiceProvision.DataAccess/
RUN dotnet restore Server/Microservices/ServiceProvision/ServiceProvision.Api/ServiceProvision.Api.csproj
COPY Server/Microservices/ServiceProvision/ServiceProvision.Api Server/Microservices/ServiceProvision/ServiceProvision.Api
COPY Server/Microservices/ServiceProvision/ServiceProvision.DataAccess Server/Microservices/ServiceProvision/ServiceProvision.DataAccess
RUN dotnet publish Server/Microservices/ServiceProvision/ServiceProvision.Api/ServiceProvision.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "ServiceProvision.Api.dll"]
