# Stage 1: build with the full SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Copy project files first, so Docker can reuse the restored packages when only code changes.
COPY global.json ./
COPY src/PolicyRag.Core/PolicyRag.Core.csproj src/PolicyRag.Core/
COPY src/PolicyRag.Api/PolicyRag.Api.csproj src/PolicyRag.Api/
RUN dotnet restore src/PolicyRag.Api

COPY src/ src/
RUN dotnet publish src/PolicyRag.Api -c Release --no-restore -o /app

# Stage 2: run with the smaller runtime image, which has no SDK or source code
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PolicyRag.Api.dll"]
