FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/BookingConcierge.Api/ backend/BookingConcierge.Api/
RUN dotnet publish backend/BookingConcierge.Api/src/BookingConcierge.Api/BookingConcierge.Api.csproj \
    --configuration Release \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    Demo__DatabasePath=/data/demo.db
EXPOSE 8080
RUN mkdir -p /data && chown $APP_UID:$APP_UID /data
COPY --from=build --chown=$APP_UID:$APP_UID /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "BookingConcierge.Api.dll"]
