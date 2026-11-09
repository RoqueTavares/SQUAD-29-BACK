FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia Directory.Build.props antes dos .csproj para que o MSBuild encontre as versões fixadas
COPY src/Directory.Build.props .

COPY src/RSIV.Domain/RSIV.Domain.csproj RSIV.Domain/
COPY src/RSIV.Application/RSIV.Application.csproj RSIV.Application/
COPY src/RSIV.Infrastructure/RSIV.Infrastructure.csproj RSIV.Infrastructure/
COPY src/RSIV.Api/RSIV.Api.csproj RSIV.Api/

RUN dotnet restore RSIV.Api/RSIV.Api.csproj

COPY src/RSIV.Domain/ RSIV.Domain/
COPY src/RSIV.Application/ RSIV.Application/
COPY src/RSIV.Infrastructure/ RSIV.Infrastructure/
COPY src/RSIV.Api/ RSIV.Api/

RUN dotnet publish RSIV.Api/RSIV.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "RSIV.Api.dll"]
