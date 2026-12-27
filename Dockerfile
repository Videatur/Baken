# Builds the two .NET images:
#   docker build --target api -t baken/api .
#   docker build --target functions -t baken/functions .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN dotnet publish src/Baken.Api --configuration Release --output /out/api \
 && dotnet publish src/Baken.Functions --configuration Release --output /out/functions

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /out/api .
ENV ASPNETCORE_HTTP_PORTS=8080
# The base image ships a non-root user; the API never needs more than that.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Baken.Api.dll"]

FROM mcr.microsoft.com/azure-functions/dotnet-isolated:4-dotnet-isolated10.0 AS functions
ENV AzureWebJobsScriptRoot=/home/site/wwwroot \
    AzureFunctionsJobHost__Logging__Console__IsEnabled=true
COPY --from=build /out/functions /home/site/wwwroot
