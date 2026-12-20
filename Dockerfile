# Builds and runs the game in a container (used by Render, Railway, Fly.io ...).
# If your project targets .NET 8, change both "10.0" tags below to "8.0".

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY FlappyPlane.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish FlappyPlane.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "FlappyPlane.dll"]
