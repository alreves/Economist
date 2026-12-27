FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Server/Economist.slnx Server/
COPY Server/FixedExpenses.Api/FixedExpenses.Api.csproj Server/FixedExpenses.Api/
COPY Server/FixedExpenses.DataAccess/FixedExpenses.DataAccess.csproj Server/FixedExpenses.DataAccess/
COPY Server/Economist.Messaging/Economist.Messaging.csproj Server/Economist.Messaging/
RUN dotnet restore Server/FixedExpenses.Api/FixedExpenses.Api.csproj
COPY Server/FixedExpenses.Api Server/FixedExpenses.Api
COPY Server/FixedExpenses.DataAccess Server/FixedExpenses.DataAccess
COPY Server/Economist.Messaging Server/Economist.Messaging
RUN dotnet publish Server/FixedExpenses.Api/FixedExpenses.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "FixedExpenses.Api.dll"]
