# Build from the repository root - the target framework and package versions live in the root
# Directory.Build.props and Directory.Packages.props, which a Weather.CLI/ context cannot see:
#   docker build -f Weather.CLI/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Restore as its own layer. Only the files restore reads are copied first, so a source edit reuses the
# cached packages instead of downloading them again.
COPY Directory.Build.props Directory.Packages.props ./
COPY Weather.CLI/Weather.CLI.csproj Weather.CLI/
RUN dotnet restore Weather.CLI/Weather.CLI.csproj

COPY Weather.CLI/ Weather.CLI/
RUN dotnet publish Weather.CLI/Weather.CLI.csproj -c Release --no-restore -o /app

# A console app needs only the .NET runtime, not the ASP.NET Core one.
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
ENTRYPOINT ["dotnet", "Weather.CLI.dll"]
