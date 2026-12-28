FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_RUNNING_IN_CONTAINER=true

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Server/Economist.slnx Server/
COPY Server/IncomeExpenses.Api/IncomeExpenses.Api.csproj Server/IncomeExpenses.Api/
COPY Server/IncomeExpenses.DataAccess/IncomeExpenses.DataAccess.csproj Server/IncomeExpenses.DataAccess/
COPY Server/Economist.Messaging/Economist.Messaging.csproj Server/Economist.Messaging/
RUN dotnet restore Server/IncomeExpenses.Api/IncomeExpenses.Api.csproj
COPY Server/IncomeExpenses.Api Server/IncomeExpenses.Api
COPY Server/IncomeExpenses.DataAccess Server/IncomeExpenses.DataAccess
COPY Server/Economist.Messaging Server/Economist.Messaging
RUN dotnet publish Server/IncomeExpenses.Api/IncomeExpenses.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "IncomeExpenses.Api.dll"]
