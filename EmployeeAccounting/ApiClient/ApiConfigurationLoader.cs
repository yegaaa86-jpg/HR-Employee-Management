using Microsoft.Extensions.Configuration;

namespace EmployeeAccounting.ApiClient;

/// <summary>
/// Загрузка и проверка параметров подключения к HTTPS веб-серверу из appsettings.json.
/// </summary>
public static class ApiConfigurationLoader
{
    public const string ConfigFileName = "appsettings.json";
    public const string ExampleFileName = "appsettings.example.json";

    public static ApiClientSettings Load(string? baseDirectory = null)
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
                throw new ClientConfigurationException(
                    $"Файл конфигурации \"{ConfigFileName}\" не найден по пути:\n{configPath}\n\n" +
                    $"Скопируйте шаблон \"{ExampleFileName}\" в \"{ConfigFileName}\" и укажите HTTPS-адрес и токен веб-сервера.");
            }
        }

        try
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(searchRoot)
                .AddJsonFile(ConfigFileName, optional: false, reloadOnChange: false)
                .Build();

            var settings = configuration
                .GetSection(ApiClientSettings.SectionName)
                .Get<ApiClientSettings>();

            if (settings is null)
            {
                throw new ClientConfigurationException(
                    $"В файле \"{configPath}\" отсутствует секция \"{ApiClientSettings.SectionName}\". " +
                    $"Проверьте структуру по шаблону \"{ExampleFileName}\".");
            }

            ValidateSettings(settings, configPath);
            return settings;
        }
        catch (ClientConfigurationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ClientConfigurationException(
                $"Ошибка чтения файла конфигурации \"{configPath}\": {ex.Message}", ex);
        }
    }

    private static void ValidateSettings(ApiClientSettings settings, string configPath)
    {
        if (string.IsNullOrWhiteSpace(settings.BaseUrl))
        {
            throw new ClientConfigurationException(
                $"В файле \"{configPath}\" не указан адрес веб-сервера Api:BaseUrl.");
        }

        if (!Uri.TryCreate(settings.BaseUrl.Trim(), UriKind.Absolute, out var uri) ||
            !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new ClientConfigurationException(
                $"Недопустимый адрес Api:BaseUrl (\"{settings.BaseUrl}\") в \"{configPath}\".\n" +
                "Клиент взаимодействует с веб-сервером исключительно по защищённому протоколу HTTPS (например, https://192.168.57.129:8443).");
        }

        if (string.IsNullOrWhiteSpace(settings.ApiToken))
        {
            throw new ClientConfigurationException(
                $"В файле \"{configPath}\" не задан токен аутентификации Api:ApiToken.");
        }
    }
}
