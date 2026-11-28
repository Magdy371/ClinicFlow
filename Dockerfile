FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ClinicFlow.sln ./
COPY src/ClinicFlow.Domain/ClinicFlow.Domain.csproj src/ClinicFlow.Domain/
COPY src/ClinicFlow.Application/ClinicFlow.Application.csproj src/ClinicFlow.Application/
COPY src/ClinicFlow.Infrastructure/ClinicFlow.Infrastructure.csproj src/ClinicFlow.Infrastructure/
COPY src/ClinicFlow.API/ClinicFlow.API.csproj src/ClinicFlow.API/
RUN dotnet restore src/ClinicFlow.API/ClinicFlow.API.csproj

COPY src/ src/
RUN dotnet publish src/ClinicFlow.API/ClinicFlow.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
USER app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "ClinicFlow.API.dll"]
