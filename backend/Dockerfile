FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ReLoop.Api/ReLoop.Api.csproj ReLoop.Api/
RUN dotnet restore ReLoop.Api/ReLoop.Api.csproj

COPY ReLoop.Api/ ReLoop.Api/
RUN dotnet publish ReLoop.Api/ReLoop.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet ReLoop.Api.dll"]
