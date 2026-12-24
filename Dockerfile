# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy only the project files first, so the restore step is cached until a package changes.
COPY TaskManagement.Domain/*.csproj TaskManagement.Domain/
COPY TaskManagement.Application/*.csproj TaskManagement.Application/
COPY TaskManagement.Infrastructure/*.csproj TaskManagement.Infrastructure/
COPY TaskManagement.API/*.csproj TaskManagement.API/
RUN dotnet restore TaskManagement.API/TaskManagement.API.csproj

COPY . .
RUN dotnet publish TaskManagement.API/TaskManagement.API.csproj -c Release -o /app --no-restore

# ---------- Run ----------
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Run as a non-root user (the APP_UID user exists in the official images).
USER $APP_UID
ENTRYPOINT ["dotnet", "TaskManagement.API.dll"]
