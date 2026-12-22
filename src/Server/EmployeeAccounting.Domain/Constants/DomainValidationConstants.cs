namespace EmployeeAccounting.Domain.Constants;

/// <summary>
/// Ограничения и инварианты предметной области учёта работников.
/// </summary>
public static class DomainValidationConstants
{
    public const int MaxPhotoSizeBytes = 10 * 1024 * 1024; // 10 МБ
    public const int MaxNameLength = 100;
    public const int MaxLookupNameLength = 200;
    public const int MaxPhoneLength = 50;
    public const int MaxEmailLength = 255;
    public const int MaxAddressLength = 500;
    public const decimal MaxSalary = 999_999_999_999_999.99m;

    public static readonly DateTime MinBirthDate = new(1900, 1, 1);

    public static readonly IReadOnlySet<string> AllowedPhotoExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".bmp"
        };
}
