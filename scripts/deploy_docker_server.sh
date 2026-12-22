#!/usr/bin/env bash
set -euo pipefail

# Автоматическое развёртывание серверной части "Учёт работников"
# в Docker-контейнерах (ASP.NET Core Kestrel HTTPS + изолированный PostgreSQL) на Ubuntu Server LTS.
#
# Использование:
#   sudo bash scripts/deploy_docker_server.sh [DB_PASSWORD] [API_AUTH_TOKEN]

if [[ "${EUID}" -ne 0 ]]; then
    echo "Ошибка: запустите скрипт с правами root (через sudo):" >&2
    echo "  sudo bash $0 [DB_PASSWORD] [API_AUTH_TOKEN]" >&2
    exit 1
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"
ENV_FILE="${PROJECT_ROOT}/.env"

DB_PASS_ARG="${1:-}"
API_TOKEN_ARG="${2:-}"

echo "==> [1/5] Установка Docker и Docker Compose..."
export DEBIAN_FRONTEND=noninteractive
if ! command -v docker >/dev/null 2>&1; then
    apt-get update -qq
    apt-get install -y -qq docker.io docker-compose-v2 openssl
fi

if ! docker compose version >/dev/null 2>&1; then
    apt-get update -qq
    apt-get install -y -qq docker-compose-v2 || apt-get install -y -qq docker-compose-plugin
fi

systemctl enable --now docker

echo "==> [2/5] Отключение хостового PostgreSQL (СУБД должна работать только внутри изолированной сети Docker)..."
systemctl stop 'postgresql@*' postgresql >/dev/null 2>&1 || true
systemctl disable postgresql >/dev/null 2>&1 || true
systemctl mask postgresql >/dev/null 2>&1 || true

VM_IP="$(hostname -I 2>/dev/null | awk '{print $1}' || true)"

echo "==> [3/5] Подготовка файла окружения .env..."
if [[ ! -f "${ENV_FILE}" || -n "${DB_PASS_ARG}" || -n "${API_TOKEN_ARG}" ]]; then
    DB_PASS="${DB_PASS_ARG:-$(openssl rand -hex 16)}"
    API_TOKEN="${API_TOKEN_ARG:-$(openssl rand -hex 24)}"

    cat > "${ENV_FILE}" <<EOF
POSTGRES_DB=hr_employees
POSTGRES_USER=hr_admin
POSTGRES_PASSWORD=${DB_PASS}
API_AUTH_TOKEN=${API_TOKEN}
API_HTTP_PORT=8080
API_HTTPS_PORT=8443
TLS_CERT_PASSWORD=
TLS_EXTRA_SAN=${VM_IP}
EOF
    chmod 600 "${ENV_FILE}"
fi

echo "==> [4/5] Настройка брандмауэра UFW (только порты веб-сервера 8080 и 8443; 5432 закрыт снаружи)..."
if command -v ufw >/dev/null 2>&1 && ufw status | grep -qi "Status: active"; then
    ufw delete allow 5432/tcp >/dev/null 2>&1 || true
    ufw allow 8080/tcp
    ufw allow 8443/tcp
fi

echo "==> [5/5] Сборка и запуск контейнеров через Docker Compose..."
cd "${PROJECT_ROOT}"
docker compose up -d --build

echo ""
echo "======================================================================"
echo " Серверная часть успешно развёрнута в Docker Compose!"
echo "======================================================================"
echo " HTTPS REST API: https://${VM_IP:-localhost}:8443"
echo " Swagger UI:     https://${VM_IP:-localhost}:8443/swagger"
echo " HTTP -> HTTPS:  http://${VM_IP:-localhost}:8080 (авторедирект 307 на 8443)"
echo " PostgreSQL:     изолирован во внутренней сети Docker (снаружи хоста не виден)"
echo "======================================================================"
