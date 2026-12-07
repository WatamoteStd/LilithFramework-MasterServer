# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS sdk
WORKDIR /app
COPY [ "MasterServer.csproj", "./" ]
RUN --mount=type=bind,source=NuGet.config,target=/app/NuGet.config dotnet restore
COPY . .
RUN dotnet publish -c Release -o out

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
COPY --from=sdk /app/out .
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT [ "dotnet", "MasterServer.dll" ]