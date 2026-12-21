using System.Net.Sockets;
using EmployeeAccounting.DAL;
using Npgsql;

namespace EmployeeAccounting.UI;

/// <summary>
/// Форматирование ошибок подключения и операций с PostgreSQL в понятные пользователю сообщения.
/// </summary>
public static class UiErrorHelper
{
    public static string FormatError(Exception exception, DatabaseSettings? settings = null)
    {
        if (exception is ConfigurationMissingException configEx)
        {
            return configEx.Message;
        }

        if (exception is PostgresException pgEx)
        {
            return pgEx.SqlState switch
            {
                PostgresErrorCodes.InvalidPassword =>
                    "Ошибка аутентификации PostgreSQL: неверный логин или пароль в appsettings.json.",
                PostgresErrorCodes.InvalidAuthorizationSpecification =>
                    "Доступ к серверу PostgreSQL отклонён правилами pg_hba.conf или неверным именем пользователя.",
                PostgresErrorCodes.InvalidCatalogName =>
                    $"База данных «{settings?.DatabaseName}» не найдена на сервере PostgreSQL.",
                PostgresErrorCodes.InsufficientPrivilege =>
                    $"Недостаточно прав у пользователя «{settings?.Username}» для выполнения операции в PostgreSQL (убедитесь, что у роли есть право CREATEDB и права на таблицы).",
                PostgresErrorCodes.ForeignKeyViolation =>
                    "Нарушена ссылочная целостность данных: выбранная запись справочника отсутствует в базе данных.",
                PostgresErrorCodes.UniqueViolation =>
                    "Запись с такими уникальными данными уже существует в базе данных.",
                _ => $"Ошибка PostgreSQL ({pgEx.SqlState}): {pgEx.MessageText}"
            };
        }

        if (exception is NpgsqlException or SocketException or TimeoutException)
        {
            var endpoint = settings is not null
                ? $"{settings.Host}:{settings.Port} (БД: {settings.DatabaseName}, пользователь: {settings.Username})"
                : "указанный в appsettings.json";

            return
                $"Не удалось подключиться к серверу PostgreSQL ({endpoint}).\n\n" +
                "Проверьте:\n" +
                "1. Запущена ли виртуальная машина Ubuntu с PostgreSQL.\n" +
                "2. Корректно ли указан IP-адрес и порт 5432 в файле appsettings.json.\n" +
                "3. Настроены ли listen_addresses = '*', pg_hba.conf и открыт ли порт 5432 в брандмауэре.\n\n" +
                $"Техническая информация: {exception.Message}";
        }

        return exception.Message;
    }

    public static void ShowError(IWin32Window? owner, string title, Exception exception, DatabaseSettings? settings = null)
    {
        var message = FormatError(exception, settings);
        MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
