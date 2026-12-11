# Build from the repository root:
#   docker build -f src/ParkingGarage.Api/Dockerfile .

# Frontend: build the static files.
FROM node:24-alpine AS web
WORKDIR /web

COPY web/package.json web/package-lock.json ./
RUN npm ci

COPY web/ ./
RUN npm run build

# API: publish.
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
# The API serves the built frontend from wwwroot.
COPY --from=web /web/dist ./wwwroot

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "ParkingGarage.Api.dll"]
