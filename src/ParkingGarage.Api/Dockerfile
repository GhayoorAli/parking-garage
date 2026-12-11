# Build from the repository root:
#   docker build -f src/ParkingGarage.Api/Dockerfile .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Only the API project is copied. global.json stays outside the image on
# purpose, so the build uses whatever SDK patch version the image has.
COPY src/ParkingGarage.Api/ParkingGarage.Api.csproj ./
RUN dotnet restore

COPY src/ParkingGarage.Api/ ./
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "ParkingGarage.Api.dll"]
