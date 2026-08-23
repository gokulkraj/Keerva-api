FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY KeervaBotonics.API.csproj .
RUN dotnet restore "KeervaBotonics.API.csproj"

COPY . .
RUN dotnet publish "KeervaBotonics.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Render injects PORT at runtime and expects the container to bind to it
# (defaults to 10000 if unset, matching Render's own default expectation).
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["sh", "-c", "dotnet KeervaBotonics.API.dll --urls http://+:${PORT:-10000}"]
