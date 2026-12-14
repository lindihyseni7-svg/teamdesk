# ── Stage 1: build ──────────────────────────────────────────────
# The SDK image has the compiler. It is big, so we use it only to build.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1

# Copy only the project file first and restore. Docker caches this step,
# so packages are downloaded again only when the .csproj changes.
COPY TeamDesk.Api/TeamDesk.Api.csproj TeamDesk.Api/
RUN dotnet restore TeamDesk.Api/TeamDesk.Api.csproj

# Now the code, then publish a Release build.
COPY TeamDesk.Api/ TeamDesk.Api/
RUN dotnet publish TeamDesk.Api/TeamDesk.Api.csproj -c Release -o /app --no-restore

# ── Stage 2: run ────────────────────────────────────────────────
# The runtime image is small and has no compiler.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Uploaded files are saved here (docker-compose mounts a volume on it).
RUN mkdir -p /app/uploads && chown -R app:app /app/uploads

# Do not run as root.
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TeamDesk.Api.dll"]
