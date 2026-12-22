using System.Diagnostics;
using EmployeeAccounting.ApiClient;

namespace EmployeeAccounting.UI;

/// <summary>
/// Общая логика UI для сохранения сформированного сервером .docx документа работника и его открытия.
/// </summary>
public static class DocumentExportUiHelper
{
    public static async Task ExportEmployeeDocxAsync(
        IWin32Window owner,
        IEmployeeApiClient apiClient,
        int employeeId,
        string employeeFullName)
    {
        var safeName = SanitizeFileName(employeeFullName);
        var defaultFileName = string.IsNullOrWhiteSpace(safeName)
            ? $"Карточка_работника_{employeeId}.docx"
            : $"Карточка_работника_{safeName}.docx";

        using var saveDialog = new SaveFileDialog
        {
            Title = "Сохранение карточки работника (.docx)",
            Filter = "Документ Microsoft Word (*.docx)|*.docx",
            DefaultExt = "docx",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = defaultFileName
        };

        if (saveDialog.ShowDialog(owner) != DialogResult.OK)
        {
            return;
        }

        var result = await apiClient.DownloadEmployeeDocumentAsync(employeeId);
        if (result is null)
        {
            MessageBox.Show(
                owner,
                "Запись работника не найдена на сервере.",
                "Формирование документа",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        await File.WriteAllBytesAsync(saveDialog.FileName, result.Value.Content);

        var openNow = MessageBox.Show(
            owner,
            $"Документ успешно сформирован и сохранён:\n{saveDialog.FileName}\n\nОткрыть сформированный файл сейчас?",
            "Документ Word (.docx) создан",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Information,
            MessageBoxDefaultButton.Button1);

        if (openNow == DialogResult.Yes)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = saveDialog.FileName,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    owner,
                    $"Файл сохранён, но не удалось автоматически запустить приложение для просмотра .docx:\n{ex.Message}",
                    "Открытие документа",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
    }

    private static string SanitizeFileName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var invalid = Path.GetInvalidFileNameChars();
        var chars = raw.Trim()
            .Select(ch => invalid.Contains(ch) ? '_' : (char.IsWhiteSpace(ch) ? '_' : ch))
            .ToArray();

        return new string(chars);
    }
}
