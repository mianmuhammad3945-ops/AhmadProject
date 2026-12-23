# Multi-stage build: SDK image compiles, small ASP.NET image runs.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY PeakPrints/PeakPrints.csproj PeakPrints/
RUN dotnet restore PeakPrints/PeakPrints.csproj
COPY . .
RUN dotnet publish PeakPrints/PeakPrints.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# Uploaded product images need a writable folder
RUN mkdir -p wwwroot/images/products && chown -R $APP_UID:$APP_UID wwwroot
USER $APP_UID
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "PeakPrints.dll"]
