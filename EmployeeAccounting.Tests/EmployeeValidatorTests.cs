using EmployeeAccounting.Application.DTOs;
using EmployeeAccounting.Application.Validation;

namespace EmployeeAccounting.Tests;

public sealed class EmployeeValidatorTests
{
    private readonly EmployeeValidator _validator = new(new PhotoValidator());

    private static EmployeeUpsertRequestDto CreateValidDto() => new()
    {
        LastName = "Иванов",
        FirstName = "Иван",
        MiddleName = "Иванович",
        BirthDate = new DateTime(1992, 6, 15),
        BirthPlaceId = 1,
        Phone = "+7 (999) 123-45-67",
        Email = "ivanov@company.ru",
        Address = "г. Москва, ул. Ленина, д. 10, кв. 5",
        PositionId = 2,
        DepartmentId = 3,
        Salary = 145000.50m,
        Notes = "Ответственный сотрудник"
    };

    [Fact]
    public void Validate_ValidEmployee_ReturnsIsValidTrue()
    {
        var result = _validator.Validate(CreateValidDto());

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_MissingAllRequiredFields_ReturnsFiveErrors()
    {
        var dto = new EmployeeUpsertRequestDto
        {
            LastName = "   ",
            FirstName = "",
            MiddleName = "",
            BirthDate = null,
            BirthPlaceId = null
        };

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.FieldName == nameof(EmployeeUpsertRequestDto.LastName));
        Assert.Contains(result.Errors, e => e.FieldName == nameof(EmployeeUpsertRequestDto.FirstName));
        Assert.Contains(result.Errors, e => e.FieldName == nameof(EmployeeUpsertRequestDto.MiddleName));
        Assert.Contains(result.Errors, e => e.FieldName == nameof(EmployeeUpsertRequestDto.BirthDate));
        Assert.Contains(result.Errors, e => e.FieldName == nameof(EmployeeUpsertRequestDto.BirthPlaceId));
    }

    [Fact]
    public void Validate_FutureBirthDate_ReturnsError()
    {
        var dto = CreateValidDto();
        dto.BirthDate = DateTime.Today.AddDays(1);

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.FieldName == nameof(EmployeeUpsertRequestDto.BirthDate));
    }

    [Theory]
    [InlineData("+7 (999) 123-45-67")]
    [InlineData("8-916-555-44-33")]
    [InlineData("123-45-67")]
    [InlineData("+375 (29) 111-22-33")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_ValidPhones_Pass(string? phone)
    {
        var dto = CreateValidDto();
        dto.Phone = phone;

        var result = _validator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("abc-def-ghij")]
    [InlineData("+7 (999 123-45-67")]
    [InlineData("+7 12345")]
    [InlineData("123456")]
    [InlineData("+1234567890123456")]
    public void Validate_InvalidPhones_ReturnPhoneError(string invalidPhone)
    {
        var dto = CreateValidDto();
        dto.Phone = invalidPhone;

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.FieldName == nameof(EmployeeUpsertRequestDto.Phone));
    }

    [Theory]
    [InlineData("ivanov@company.ru")]
    [InlineData("hr.specialist+test@sub.enterprise.org")]
    [InlineData("")]
    [InlineData(null)]
    public void Validate_ValidEmails_Pass(string? email)
    {
        var dto = CreateValidDto();
        dto.Email = email;

        var result = _validator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("user@localhost")]
    [InlineData("ivan..petrov@company.ru")]
    [InlineData("Ivan <ivan@company.ru>")]
    [InlineData("@company.ru")]
    public void Validate_InvalidEmails_ReturnEmailError(string invalidEmail)
    {
        var dto = CreateValidDto();
        dto.Email = invalidEmail;

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.FieldName == nameof(EmployeeUpsertRequestDto.Email));
    }

    [Fact]
    public void Validate_NegativeSalary_ReturnsSalaryError()
    {
        var dto = CreateValidDto();
        dto.Salary = -1m;

        var result = _validator.Validate(dto);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.FieldName == nameof(EmployeeUpsertRequestDto.Salary));
    }
}
