FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props ./
COPY Server/Economist.slnx Server/
COPY Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.Api/ActualServiceQuantitiesRegister.Api.csproj Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.Api/
COPY Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.DataAccess/ActualServiceQuantitiesRegister.DataAccess.csproj Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.DataAccess/
COPY Server/Shared/Economist.Documents/Economist.Documents.csproj Server/Shared/Economist.Documents/
COPY Server/Shared/Economist.Http/Economist.Http.csproj Server/Shared/Economist.Http/
COPY Server/Shared/Economist.Messaging/Economist.Messaging.csproj Server/Shared/Economist.Messaging/
RUN dotnet restore Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.Api/ActualServiceQuantitiesRegister.Api.csproj
COPY Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.Api Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.Api
COPY Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.DataAccess Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.DataAccess
COPY Server/Shared/Economist.Documents Server/Shared/Economist.Documents
COPY Server/Shared/Economist.Http Server/Shared/Economist.Http
COPY Server/Shared/Economist.Messaging Server/Shared/Economist.Messaging
RUN dotnet publish Server/Microservices/ActualServiceQuantitiesRegister/ActualServiceQuantitiesRegister.Api/ActualServiceQuantitiesRegister.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "ActualServiceQuantitiesRegister.Api.dll"]
