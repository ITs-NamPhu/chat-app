# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj files first để tận dụng cache của Docker layer khi restore.
COPY ChatApp.Domain/ChatApp.Domain.csproj ChatApp.Domain/
COPY ChatApp.Application/ChatApp.Application.csproj ChatApp.Application/
COPY ChatApp.Infrastructure/ChatApp.Infrastructure.csproj ChatApp.Infrastructure/
COPY ChatApp.WebApi/ChatApp.WebApi.csproj ChatApp.WebApi/

RUN dotnet restore ChatApp.WebApi/ChatApp.WebApi.csproj

COPY . .
RUN dotnet publish ChatApp.WebApi/ChatApp.WebApi.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Thư mục upload file (appsettings: FileSettings:UploadDir = wwwroot/uploads).
RUN mkdir -p /app/wwwroot/uploads && chown -R app:app /app

COPY --from=build --chown=app:app /app/publish .

USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "ChatApp.WebApi.dll"]
