FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY Server/Economist.slnx Server/
COPY Server/Shared/Economist.Http/Economist.Http.csproj Server/Shared/Economist.Http/
COPY Server/Shared/Economist.Documents/Economist.Documents.csproj Server/Shared/Economist.Documents/
COPY Server/Shared/Economist.Messaging/Economist.Messaging.csproj Server/Shared/Economist.Messaging/
COPY Server/Shared/Economist.Outbox/Economist.Outbox.csproj Server/Shared/Economist.Outbox/
COPY Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.Api/ServiceCostCalculations.Api.csproj Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.Api/
COPY Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.DataAccess/ServiceCostCalculations.DataAccess.csproj Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.DataAccess/
RUN dotnet restore Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.Api/ServiceCostCalculations.Api.csproj
COPY Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.Api Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.Api
COPY Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.DataAccess Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.DataAccess
COPY Server/Shared/Economist.Documents Server/Shared/Economist.Documents
COPY Server/Shared/Economist.Messaging Server/Shared/Economist.Messaging
COPY Server/Shared/Economist.Outbox Server/Shared/Economist.Outbox
COPY Server/Shared/Economist.Http Server/Shared/Economist.Http
RUN dotnet publish Server/Microservices/ServiceCostCalculations/ServiceCostCalculations.Api/ServiceCostCalculations.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "ServiceCostCalculations.Api.dll"]
