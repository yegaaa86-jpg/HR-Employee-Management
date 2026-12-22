using EmployeeAccounting.Application.Validation;
using EmployeeAccounting.Domain.Constants;

namespace EmployeeAccounting.Tests;

public sealed class PhotoValidatorTests
{
    private readonly PhotoValidator _validator = new();

    private static byte[] CreateValidPngHeader(int totalSize = 64)
    {
        var bytes = new byte[totalSize];
        byte[] sig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        Array.Copy(sig, bytes, sig.Length);
        return bytes;
    }

    private static byte[] CreateValidJpegHeader(int totalSize = 64)
    {
        var bytes = new byte[totalSize];
        bytes[0] = 0xFF;
        bytes[1] = 0xD8;
        bytes[2] = 0xFF;
        return bytes;
    }

    private static byte[] CreateValidBmpHeader(int totalSize = 64)
    {
        var bytes = new byte[totalSize];
        bytes[0] = 0x42;
        bytes[1] = 0x4D;
        return bytes;
    }

    [Fact]
    public void Validate_NullPhoto_Passes()
    {
        var result = _validator.Validate(null, null);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_SupportedFormatsWithin10Mb_Pass()
    {
        Assert.True(_validator.Validate(CreateValidPngHeader(), "avatar.png").IsValid);
        Assert.True(_validator.Validate(CreateValidJpegHeader(), "photo.jpg").IsValid);
        Assert.True(_validator.Validate(CreateValidJpegHeader(), "photo.jpeg").IsValid);
        Assert.True(_validator.Validate(CreateValidBmpHeader(), "scan.bmp").IsValid);
    }

    [Fact]
    public void Validate_Exact10MbPng_Passes()
    {
        var exact10Mb = CreateValidPngHeader(DomainValidationConstants.MaxPhotoSizeBytes);
        var result = _validator.Validate(exact10Mb, "large.png");

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_Over10Mb_ReturnsSizeError()
    {
        var over10Mb = CreateValidPngHeader(DomainValidationConstants.MaxPhotoSizeBytes + 1);
        var result = _validator.Validate(over10Mb, "too_large.png");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Message.Contains("10 МБ", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_UnsupportedExtension_ReturnsFormatError()
    {
        var result = _validator.Validate(CreateValidPngHeader(), "anim.gif");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.FieldName == "Photo");
    }

    [Fact]
    public void Validate_SpoofedExtensionWithNonImageBytes_ReturnsSignatureError()
    {
        var fakeBytes = "MZ_FAKE_EXECUTABLE_CONTENT"u8.ToArray();
        var result = _validator.Validate(fakeBytes, "malware.jpg");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.FieldName == "Photo");
    }
}
