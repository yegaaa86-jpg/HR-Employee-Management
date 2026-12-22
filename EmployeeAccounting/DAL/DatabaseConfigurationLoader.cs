using Microsoft.Extensions.Configuration;

namespace EmployeeAccounting.DAL;

/// <summary>
/// Загрузчик настроек подключения к PostgreSQL из appsettings.json.
/// </summary>
public static class DatabaseConfigurationLoader
{
    public const string ConfigFileName = "appsettings.json";
    public const string ExampleFileName = "appsettings.example.json";

    public static DatabaseSettings Load(string? baseDirectory = null)
    {
        var searchRoot = baseDirectory ?? AppContext.BaseDirectory;
        var configPath = Path.Combine(searchRoot, ConfigFileName);

        if (!File.Exists(configPath))
        {
            var currentDirPath = Path.Combine(Directory.GetCurrentDirectory(), ConfigFileName);
            if (File.Exists(currentDirPath))
            {
                searchRoot = Directory.GetCurrentDirectory();
                configPath = currentDirPath;
            }
            else
            {
                throw new ConfigurationMissingException(
                    $"Файл конфигурации \"{ConfigFileName}\" не найден по пути:\n{configPath}\n\n" +
                    $"Скопируйте шаблон \"{ExampleFileName}\" в \"{ConfigFileName}\" рядом с исполняемым файлом " +
                    "(или в папку проекта EmployeeAccounting) и укажите параметры подключения к PostgreSQL.");
            }
        }

        try
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(searchRoot)
                .AddJsonFile(ConfigFileName, optional: false, reloadOnChange: false)
                .Build();

            var settings = configuration
                .GetSection(DatabaseSettings.SectionName)
                .Get<DatabaseSettings>();

            if (settings is null)
            {
                throw new ConfigurationMissingException(
                    $"В файле \"{configPath}\" отсутствует секция \"{DatabaseSettings.SectionName}\". " +
                    $"Проверьте структуру по шаблону \"{ExampleFileName}\".");
            }

            ValidateSettings(settings, configPath);
            return settings;
        }
        catch (ConfigurationMissingException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ConfigurationMissingException(
                $"Ошибка чтения файла конфигурации \"{configPath}\": {ex.Message}", ex);
        }
    }

    private static void ValidateSettings(DatabaseSettings settings, string configPath)
    {
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            throw new ConfigurationMissingException(
                $"В файле \"{configPath}\" не указан параметр Database:Host.");
        }

        if (settings.Port is < 1 or > 65535)
        {
            throw new ConfigurationMissingException(
                $"В файле \"{configPath}\" указан некорректный порт Database:Port ({settings.Port}).");
        }

        if (string.IsNullOrWhiteSpace(settings.DatabaseName))
        {
            throw new ConfigurationMissingException(
                $"В файле \"{configPath}\" не указано имя базы данных Database:DatabaseName.");
        }

        if (string.IsNullOrWhiteSpace(settings.Username))
        {
            throw new ConfigurationMissingException(
                $"В файле \"{configPath}\" не указан пользователь Database:Username.");
        }
    }
}
