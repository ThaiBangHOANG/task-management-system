FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY TaskManagementSystem.API.csproj .

RUN dotnet restore TaskManagementSystem.API.csproj

COPY . .

RUN dotnet publish TaskManagementSystem.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "TaskManagementSystem.API.dll"]