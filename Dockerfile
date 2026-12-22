# Сборка серверной части (Clean Architecture ASP.NET Core 10 LTS)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/Server/EmployeeAccounting.Domain/EmployeeAccounting.Domain.csproj", "src/Server/EmployeeAccounting.Domain/"]
COPY ["src/Server/EmployeeAccounting.Application/EmployeeAccounting.Application.csproj", "src/Server/EmployeeAccounting.Application/"]
COPY ["src/Server/EmployeeAccounting.Infrastructure/EmployeeAccounting.Infrastructure.csproj", "src/Server/EmployeeAccounting.Infrastructure/"]
COPY ["src/Server/EmployeeAccounting.Api/EmployeeAccounting.Api.csproj", "src/Server/EmployeeAccounting.Api/"]

RUN dotnet restore "src/Server/EmployeeAccounting.Api/EmployeeAccounting.Api.csproj"

COPY ["src/Server/", "src/Server/"]
RUN dotnet publish "src/Server/EmployeeAccounting.Api/EmployeeAccounting.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Финальный образ среды выполнения Kestrel
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Установка шрифтов и fontconfig для корректной генерации отчётов (.docx / изображения) в Linux-контейнере
RUN apt-get update \
    && apt-get install -y --no-install-recommends fontconfig fonts-dejavu-core libicu-dev \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .
RUN mkdir -p /app/certs

EXPOSE 8080
EXPOSE 8443

ENTRYPOINT ["dotnet", "EmployeeAccounting.Api.dll"]
