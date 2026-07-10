FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["exchange_updates.csproj", "."]
RUN dotnet restore "./exchanges_updates.csproj"
COPY . .
RUN dotnet publish "exchanges_updates.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "exchange_updates.dll"]



