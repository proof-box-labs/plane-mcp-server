FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files preserving relative folder structure
COPY dotnet-mcp-starter-http/*.csproj dotnet-mcp-starter-http/
COPY Plane.Core/*.csproj Plane.Core/

# Restore using the main project path
RUN dotnet restore dotnet-mcp-starter-http/dotnet-mcp-starter-http.csproj

# Copy all source files
COPY . .

# Move into the web app directory and publish
WORKDIR /src/dotnet-mcp-starter-http
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "dotnet-mcp-starter-http.dll"]