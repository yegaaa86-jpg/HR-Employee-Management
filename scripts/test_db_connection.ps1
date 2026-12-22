<#
.SYNOPSIS
    Проверяет сетевую доступность PostgreSQL (порт 5432) на виртуальной машине Ubuntu.

.EXAMPLE
    .\scripts\test_db_connection.ps1 -HostName 192.168.100.128
.EXAMPLE
    .\scripts\test_db_connection.ps1
    (Автоматически берёт Host и Port из EmployeeAccounting\appsettings.json)
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$HostName,

    [Parameter(Position = 1)]
    [int]$Port = 5432
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($HostName)) {
    $repoRoot = Split-Path -Parent $PSScriptRoot
    $configPath = Join-Path $repoRoot "EmployeeAccounting\appsettings.json"

    if (-not (Test-Path $configPath)) {
        Write-Error "Не указан параметр -HostName, а файл конфигурации '$configPath' не найден. Укажите IP вручную: .\scripts\test_db_connection.ps1 -HostName 192.168.X.X"
        exit 1
    }

    $config = Get-Content -Path $configPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $HostName = $config.Database.Host
    if ($config.Database.Port) {
        $Port = [int]$config.Database.Port
    }

    if ([string]::IsNullOrWhiteSpace($HostName) -or $HostName -match 'X\.X') {
        Write-Error "В '$configPath' ещё указан шаблонный адрес ('$HostName'). Укажите реальный IP виртуальной машины: .\scripts\test_db_connection.ps1 -HostName <IP_ВМ>"
        exit 1
    }
}

Write-Host "Проверка TCP-подключения к PostgreSQL (${HostName}:${Port})..." -ForegroundColor Cyan

$result = Test-NetConnection -ComputerName $HostName -Port $Port -WarningAction SilentlyContinue

if ($result.TcpTestSucceeded) {
    Write-Host "[OK] Порт ${Port} на узле ${HostName} доступен!" -ForegroundColor Green
    Write-Host "     Можно запускать приложение EmployeeAccounting." -ForegroundColor Green
    exit 0
}
else {
    Write-Host "[ОШИБКА] Не удалось подключиться к ${HostName}:${Port}." -ForegroundColor Red
    Write-Host "Проверьте:" -ForegroundColor Yellow
    Write-Host "  1. Виртуальная машина Ubuntu запущена и имеет сетевой адаптер NAT или Bridged."
    Write-Host "  2. IP-адрес ВМ совпадает с ${HostName} (команда 'hostname -I' внутри Ubuntu)."
    Write-Host "  3. На ВМ выполнен скрипт 'sudo bash setup_postgres.sh' (listen_addresses='*', pg_hba.conf, порт 5432)."
    Write-Host "  4. Служба PostgreSQL активна ('sudo systemctl status postgresql')."
    exit 1
}
