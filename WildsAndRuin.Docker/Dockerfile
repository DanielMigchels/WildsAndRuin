FROM node:24-bookworm-slim AS browser
WORKDIR /src/WildsAndRuin.UI
COPY WildsAndRuin.UI/package*.json ./
RUN npm ci
COPY WildsAndRuin.UI/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS server
WORKDIR /src/WildsAndRuin.API
COPY WildsAndRuin.API/ ./
COPY --from=browser /src/WildsAndRuin.API/wwwroot/ ./wwwroot/
RUN dotnet publish -c Release -o /out -p:SkipClient=true

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=server /out/ ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "WildsAndRuin.API.dll"]
