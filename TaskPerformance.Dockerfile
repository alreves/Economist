FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Server/Economist.slnx Server/
COPY Server/TaskPerformance.Api/TaskPerformance.Api.csproj Server/TaskPerformance.Api/
COPY Server/TaskPerformance.DataAccess/TaskPerformance.DataAccess.csproj Server/TaskPerformance.DataAccess/
RUN dotnet restore Server/TaskPerformance.Api/TaskPerformance.Api.csproj
COPY Server/TaskPerformance.Api Server/TaskPerformance.Api
COPY Server/TaskPerformance.DataAccess Server/TaskPerformance.DataAccess
RUN dotnet publish Server/TaskPerformance.Api/TaskPerformance.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "TaskPerformance.Api.dll"]
