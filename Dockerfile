FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["BankApp.api/BankApp.api.csproj", "BankApp.api/"]
RUN dotnet restore "BankApp.api/BankApp.api.csproj"
COPY . .
WORKDIR "/src/BankApp.api"
RUN dotnet publish "BankApp.api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BankApp.api.dll"]
