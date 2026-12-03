FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/Support.Contracts/Support.Contracts.csproj src/Support.Contracts/
COPY src/Support.Infrastructure/Support.Infrastructure.csproj src/Support.Infrastructure/
COPY src/Support.NotificationService/Support.NotificationService.csproj src/Support.NotificationService/
RUN dotnet restore src/Support.NotificationService/Support.NotificationService.csproj
COPY src/Support.Contracts/ src/Support.Contracts/
COPY src/Support.Infrastructure/ src/Support.Infrastructure/
COPY src/Support.NotificationService/ src/Support.NotificationService/
RUN dotnet publish src/Support.NotificationService/Support.NotificationService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8081
EXPOSE 8081
ENTRYPOINT ["dotnet", "Support.NotificationService.dll"]
