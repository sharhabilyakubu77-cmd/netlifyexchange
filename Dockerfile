FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["exchange_updates /exchange_updates /exchange_updates.csproj", "./"]
RUN dotnet restore "./exchange_updates.csproj"
COPY ["exchange_updates /exchange_updates /", "./"]
RUN dotnet publish "exchange_updates.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish.
ENTRYPOINT ["dotnet", "exchange_updates.dll"]



