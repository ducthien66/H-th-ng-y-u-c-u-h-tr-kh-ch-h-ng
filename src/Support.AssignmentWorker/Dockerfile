FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/Support.Contracts/Support.Contracts.csproj src/Support.Contracts/
COPY src/Support.Infrastructure/Support.Infrastructure.csproj src/Support.Infrastructure/
COPY src/Support.AssignmentWorker/Support.AssignmentWorker.csproj src/Support.AssignmentWorker/
RUN dotnet restore src/Support.AssignmentWorker/Support.AssignmentWorker.csproj
COPY src/Support.Contracts/ src/Support.Contracts/
COPY src/Support.Infrastructure/ src/Support.Infrastructure/
COPY src/Support.AssignmentWorker/ src/Support.AssignmentWorker/
RUN dotnet publish src/Support.AssignmentWorker/Support.AssignmentWorker.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Support.AssignmentWorker.dll"]
