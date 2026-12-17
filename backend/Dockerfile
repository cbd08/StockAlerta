FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY global.json ./
COPY src/StockAlerta.Domain/*.csproj src/StockAlerta.Domain/
COPY src/StockAlerta.Application/*.csproj src/StockAlerta.Application/
COPY src/StockAlerta.Infrastructure/*.csproj src/StockAlerta.Infrastructure/
COPY src/StockAlerta.API/*.csproj src/StockAlerta.API/
RUN dotnet restore src/StockAlerta.API/StockAlerta.API.csproj
COPY src/ src/
RUN dotnet publish src/StockAlerta.API/StockAlerta.API.csproj -c Release --no-restore -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app
COPY --from=build /out/ ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "StockAlerta.API.dll"]
