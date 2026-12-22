namespace EmployeeAccounting.BLL;

/// <summary>
/// Валидатор фотографий работников: проверяет лимит 10 МБ, расширение и сигнатуру изображения (JPG, JPEG, PNG, BMP).
/// </summary>
public sealed class PhotoValidator : IPhotoValidator
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public ValidationResult Validate(byte[]? photoBytes, string? fileName = null)
    {
        var result = new ValidationResult();

        if (photoBytes is null)
        {
            return result;
        }

        if (photoBytes.Length == 0)
        {
            result.AddError("Photo", "Файл фотографии пустой. Выберите корректное изображение.");
            return result;
        }

        if (photoBytes.Length > ValidationConstants.MaxPhotoSizeBytes)
        {
            var sizeMb = photoBytes.Length / (1024.0 * 1024.0);
            result.AddError(
                "Photo",
                $"Размер фотографии ({sizeMb:F2} МБ) превышает допустимый предел 10 МБ.");
        }

        if (!string.IsNullOrWhiteSpace(fileName))
        {
            var extension = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(extension) ||
                !ValidationConstants.AllowedPhotoExtensions.Contains(extension))
            {
                result.AddError(
                    "Photo",
                    "Недопустимый формат файла фотографии. Поддерживаются только JPG, JPEG, PNG и BMP.");
            }
        }

        if (!HasSupportedImageSignature(photoBytes))
        {
            result.AddError(
                "Photo",
                "Содержимое файла не соответствует формату изображения JPG, JPEG, PNG или BMP.");
        }

        return result;
    }

    private static bool HasSupportedImageSignature(byte[] bytes)
    {
        return IsJpeg(bytes) || IsPng(bytes) || IsBmp(bytes);
    }

    private static bool IsJpeg(byte[] bytes)
    {
        return bytes.Length >= 3 &&
               bytes[0] == 0xFF &&
               bytes[1] == 0xD8 &&
               bytes[2] == 0xFF;
    }

    private static bool IsPng(byte[] bytes)
    {
        if (bytes.Length < PngSignature.Length)
        {
            return false;
        }

        for (var i = 0; i < PngSignature.Length; i++)
        {
            if (bytes[i] != PngSignature[i])
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsBmp(byte[] bytes)
    {
        return bytes.Length >= 2 &&
               bytes[0] == 0x42 &&
               bytes[1] == 0x4D;
    }
}
