# Build the React/Vite frontend
FROM node:22-bookworm-slim AS frontend
WORKDIR /src/Frontend
COPY Frontend/package*.json ./
RUN npm ci
COPY Frontend/ ./
RUN npm run build

# Publish the ASP.NET Core API with the frontend in wwwroot
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Backend/VemedERP.Api/ ./Backend/VemedERP.Api/
COPY --from=frontend /src/Frontend/dist ./Backend/VemedERP.Api/wwwroot
WORKDIR /src/Backend/VemedERP.Api
RUN dotnet restore VemedERP.Api.csproj
RUN dotnet publish VemedERP.Api.csproj -c Release -o /app/publish --no-restore

# Small production runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "VemedERP.Api.dll"]
