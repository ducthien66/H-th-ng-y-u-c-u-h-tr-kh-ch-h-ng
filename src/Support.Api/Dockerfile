FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/Support.Contracts/Support.Contracts.csproj src/Support.Contracts/
COPY src/Support.Infrastructure/Support.Infrastructure.csproj src/Support.Infrastructure/
COPY src/Support.Api/Support.Api.csproj src/Support.Api/
RUN dotnet restore src/Support.Api/Support.Api.csproj
COPY src/Support.Contracts/ src/Support.Contracts/
COPY src/Support.Infrastructure/ src/Support.Infrastructure/
COPY src/Support.Api/ src/Support.Api/
RUN dotnet publish src/Support.Api/Support.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Support.Api.dll"]
