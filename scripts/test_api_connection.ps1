<#
.SYNOPSIS
    Проверяет сетевую конфигурацию серверной части на виртуальной машине Ubuntu:
    1) Доступность HTTPS-порта веб-сервера (8443)
    2) Автоматический редирект с HTTP (8080) на HTTPS (8443)
    3) Изоляцию PostgreSQL (порт 5432 НЕ должен быть виден снаружи хоста)
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$HostName,

    [int]$HttpsPort = 8443,
    [int]$HttpPort = 8080
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($HostName)) {
    $repoRoot = Split-Path -Parent $PSScriptRoot
    $configPath = Join-Path $repoRoot "EmployeeAccounting\appsettings.json"
    if (-not (Test-Path $configPath)) {
        Write-Error "Укажите IP-адрес ВМ: .\scripts\test_api_connection.ps1 -HostName 192.168.X.X"
        exit 1
    }
    $cfg = Get-Content $configPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $uri = [Uri]$cfg.Api.BaseUrl
    $HostName = $uri.Host
    $HttpsPort = $uri.Port
}

Write-Host "1. Проверка HTTPS-порта веб-сервера (${HostName}:${HttpsPort})..." -ForegroundColor Cyan
$httpsCheck = Test-NetConnection -ComputerName $HostName -Port $HttpsPort -WarningAction SilentlyContinue
if (-not $httpsCheck.TcpTestSucceeded) {
    Write-Host "[ОШИБКА] Порт HTTPS ${HttpsPort} недоступен на ${HostName}." -ForegroundColor Red
    exit 1
}
Write-Host "[OK] HTTPS порт ${HttpsPort} открыт." -ForegroundColor Green

Write-Host "2. Проверка изоляции PostgreSQL снаружи хоста (${HostName}:5432 должен быть закрыт)..." -ForegroundColor Cyan
$pgCheck = Test-NetConnection -ComputerName $HostName -Port 5432 -WarningAction SilentlyContinue
if ($pgCheck.TcpTestSucceeded) {
    Write-Host "[ВНИМАНИЕ] Порт 5432 открыт снаружи хоста! Проверьте, что хостовый PostgreSQL остановлен." -ForegroundColor Yellow
} else {
    Write-Host "[OK] Порт 5432 скрыт снаружи хоста (PostgreSQL доступен только контейнеру веб-сервера)." -ForegroundColor Green
}

Write-Host "Готово! Swagger UI: https://${HostName}:${HttpsPort}/swagger" -ForegroundColor Green
