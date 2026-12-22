#!/usr/bin/env bash
set -euo pipefail

# Автоматическая установка и настройка PostgreSQL на Ubuntu Server LTS
# для проекта "Учёт работников" (Этап I).
#
# Использование:
#   sudo bash setup_postgres.sh                     # интерактивный ввод логина и пароля
#   sudo bash setup_postgres.sh hr_admin            # запрос пароля интерактивно
#   sudo bash setup_postgres.sh hr_admin 'MyPass'   # полностью неинтерактивный запуск

if [[ "${EUID}" -ne 0 ]]; then
    echo "Ошибка: запустите скрипт с правами root (через sudo):" >&2
    echo "  sudo bash $0 [username] [password]" >&2
    exit 1
fi

DEFAULT_USER="hr_admin"
DB_USER="${1:-}"
DB_PASS="${2:-}"

if [[ -z "${DB_USER}" ]]; then
    read -r -p "Имя пользователя PostgreSQL [${DEFAULT_USER}]: " DB_USER
    DB_USER="${DB_USER:-${DEFAULT_USER}}"
fi

if [[ ! "${DB_USER}" =~ ^[a-zA-Z_][a-zA-Z0-9_]{0,62}$ ]]; then
    echo "Ошибка: недопустимое имя роли PostgreSQL '${DB_USER}'." >&2
    exit 1
fi

if [[ -z "${DB_PASS}" ]]; then
    while true; do
        read -r -s -p "Пароль для роли '${DB_USER}': " DB_PASS
        echo
        if [[ -z "${DB_PASS}" ]]; then
            echo "Пароль не может быть пустым. Повторите ввод."
            continue
        fi
        read -r -s -p "Подтвердите пароль: " DB_PASS_CONFIRM
        echo
        if [[ "${DB_PASS}" != "${DB_PASS_CONFIRM}" ]]; then
            echo "Пароли не совпадают. Повторите ввод."
            continue
        fi
        break
    done
fi

echo "==> [1/5] Установка PostgreSQL и postgresql-contrib..."
export DEBIAN_FRONTEND=noninteractive
apt-get update -qq
apt-get install -y -qq postgresql postgresql-contrib

echo "==> [2/5] Определение установленной версии PostgreSQL..."
PG_VERSION="$(ls -1 /etc/postgresql | sort -V | tail -n 1)"
if [[ -z "${PG_VERSION}" ]]; then
    echo "Ошибка: не найден каталог конфигурации в /etc/postgresql/." >&2
    exit 1
fi

PG_CLUSTER="main"
PG_CONF_DIR="/etc/postgresql/${PG_VERSION}/${PG_CLUSTER}"
PG_CONF="${PG_CONF_DIR}/postgresql.conf"
PG_HBA="${PG_CONF_DIR}/pg_hba.conf"

if [[ ! -f "${PG_CONF}" || ! -f "${PG_HBA}" ]]; then
    echo "Ошибка: файлы конфигурации не найдены в ${PG_CONF_DIR}." >&2
    exit 1
fi

echo "    Обнаружен PostgreSQL ${PG_VERSION} (${PG_CONF_DIR})"

echo "==> [3/5] Настройка сетевого доступа (listen_addresses='*' и scram-sha-256)..."
if grep -qE "^[#[:space:]]*listen_addresses[[:space:]]*=" "${PG_CONF}"; then
    sed -i -E "s|^[#[:space:]]*listen_addresses[[:space:]]*=.*|listen_addresses = '*'|" "${PG_CONF}"
else
    echo "listen_addresses = '*'" >> "${PG_CONF}"
fi

if grep -qE "^[#[:space:]]*password_encryption[[:space:]]*=" "${PG_CONF}"; then
    sed -i -E "s|^[#[:space:]]*password_encryption[[:space:]]*=.*|password_encryption = scram-sha-256|" "${PG_CONF}"
else
    echo "password_encryption = scram-sha-256" >> "${PG_CONF}"
fi

HBA_RULE_V4="host    all             all             0.0.0.0/0               scram-sha-256"
if ! grep -qE "^host[[:space:]]+all[[:space:]]+all[[:space:]]+0\.0\.0\.0/0[[:space:]]+scram-sha-256" "${PG_HBA}"; then
    printf "\n# Доступ для Desktop-клиента EmployeeAccounting (scram-sha-256)\n%s\n" "${HBA_RULE_V4}" >> "${PG_HBA}"
fi

echo "==> [4/5] Перезапуск службы PostgreSQL и создание роли '${DB_USER}' с правом CREATEDB..."
systemctl enable postgresql >/dev/null 2>&1 || true
systemctl restart postgresql

sudo -u postgres psql -v ON_ERROR_STOP=1 -v db_user="${DB_USER}" -v db_pass="${DB_PASS}" <<'EOSQL'
SELECT CASE
    WHEN EXISTS (SELECT 1 FROM pg_roles WHERE rolname = :'db_user')
        THEN format('ALTER ROLE %I WITH LOGIN CREATEDB PASSWORD %L', :'db_user', :'db_pass')
    ELSE
        format('CREATE ROLE %I WITH LOGIN CREATEDB PASSWORD %L', :'db_user', :'db_pass')
END
\gexec
EOSQL

echo "==> [5/5] Проверка брандмауэра UFW..."
if command -v ufw >/dev/null 2>&1; then
    if ufw status | grep -qi "Status: active"; then
        ufw allow 5432/tcp
        echo "    Порт 5432/tcp открыт в UFW."
    else
        echo "    UFW установлен, но не активен (открытие порта не требуется)."
    fi
else
    echo "    UFW не установлен."
fi

VM_IPS="$(hostname -I 2>/dev/null | xargs || true)"

echo ""
echo "============================================================"
echo " PostgreSQL ${PG_VERSION} успешно установлен и настроен!"
echo "============================================================"
echo " Статус службы:  $(systemctl is-active postgresql)"
echo " Роль БД:        ${DB_USER} (LOGIN, CREATEDB)"
echo " Порт:           5432"
echo " IP-адрес(а) ВМ: ${VM_IPS:-не определён}"
echo ""
echo " Следующий шаг на Windows 11:"
echo " 1. Проверьте доступность порта: .\\scripts\\test_db_connection.ps1 -HostName <IP_ВМ>"
echo " 2. Укажите IP-адрес ВМ, логин '${DB_USER}' и заданный пароль в EmployeeAccounting\\appsettings.json"
echo " 3. Запустите EmployeeAccounting — БД и таблицы создадутся автоматически."
echo "============================================================"
