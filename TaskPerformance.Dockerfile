FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Server/Economist.slnx Server/
COPY Server/Microservices/TaskPerformance/TaskPerformance.Api/TaskPerformance.Api.csproj Server/Microservices/TaskPerformance/TaskPerformance.Api/
COPY Server/Microservices/TaskPerformance/TaskPerformance.DataAccess/TaskPerformance.DataAccess.csproj Server/Microservices/TaskPerformance/TaskPerformance.DataAccess/
RUN dotnet restore Server/Microservices/TaskPerformance/TaskPerformance.Api/TaskPerformance.Api.csproj
COPY Server/Microservices/TaskPerformance/TaskPerformance.Api Server/Microservices/TaskPerformance/TaskPerformance.Api
COPY Server/Microservices/TaskPerformance/TaskPerformance.DataAccess Server/Microservices/TaskPerformance/TaskPerformance.DataAccess
RUN dotnet publish Server/Microservices/TaskPerformance/TaskPerformance.Api/TaskPerformance.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "TaskPerformance.Api.dll"]
