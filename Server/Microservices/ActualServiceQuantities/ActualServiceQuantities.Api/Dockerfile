FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY Server/Economist.slnx Server/
COPY Server/Shared/Economist.Http/Economist.Http.csproj Server/Shared/Economist.Http/
COPY Server/Shared/Economist.Organization/Economist.Organization.csproj Server/Shared/Economist.Organization/
COPY Server/Shared/Economist.Documents/Economist.Documents.csproj Server/Shared/Economist.Documents/
COPY Server/Shared/Economist.Messaging/Economist.Messaging.csproj Server/Shared/Economist.Messaging/
COPY Server/Shared/Economist.Outbox/Economist.Outbox.csproj Server/Shared/Economist.Outbox/
COPY Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.Api/ActualServiceQuantities.Api.csproj Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.Api/
COPY Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.DataAccess/ActualServiceQuantities.DataAccess.csproj Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.DataAccess/
RUN dotnet restore Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.Api/ActualServiceQuantities.Api.csproj
COPY Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.Api Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.Api
COPY Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.DataAccess Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.DataAccess
COPY Server/Shared/Economist.Documents Server/Shared/Economist.Documents
COPY Server/Shared/Economist.Messaging Server/Shared/Economist.Messaging
COPY Server/Shared/Economist.Outbox Server/Shared/Economist.Outbox
COPY Server/Shared/Economist.Http Server/Shared/Economist.Http
COPY Server/Shared/Economist.Organization Server/Shared/Economist.Organization
RUN dotnet publish Server/Microservices/ActualServiceQuantities/ActualServiceQuantities.Api/ActualServiceQuantities.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "ActualServiceQuantities.Api.dll"]
