using System.ComponentModel.DataAnnotations;
using BookBuddy.Dtos;

namespace BookBuddy.Tests;

/// ContactValidationTests - testira pravila validacije kontakta (ime obavezno, bar telefon ili email)
public class ContactValidationTests
{
    /// Validate - pokrece istu validaciju koju MVC pokrece pri slanju forme i vraca listu gresaka
    private static List<ValidationResult> Validate(ContactDto dto)
    {
        List<ValidationResult> errors = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), errors, true);
        return errors;
    }

    [Fact]
    public void Contact_WithNameAndPhone_IsValid()
    {
        ContactDto dto = new ContactDto { FirstName = "Ana", Phone = "064 123 4567" };

        Assert.Empty(Validate(dto));
    }

    [Fact]
    public void Contact_WithNameAndEmail_IsValid()
    {
        ContactDto dto = new ContactDto { FirstName = "Ana", Email = "ana@example.com" };

        Assert.Empty(Validate(dto));
    }

    [Fact]
    public void Contact_WithoutPhoneAndEmail_IsInvalid()
    {
        ContactDto dto = new ContactDto { FirstName = "Ana" };

        List<ValidationResult> errors = Validate(dto);

        Assert.Single(errors);
        Assert.Equal("Unesite telefon ili email.", errors[0].ErrorMessage);
    }

    [Fact]
    public void Contact_WithoutFirstName_IsInvalid()
    {
        ContactDto dto = new ContactDto { Phone = "0641234567" };

        List<ValidationResult> errors = Validate(dto);

        Assert.Single(errors);
        Assert.Equal("Ime je obavezno.", errors[0].ErrorMessage);
    }

    [Fact]
    public void Contact_WithBadEmail_IsInvalid()
    {
        ContactDto dto = new ContactDto { FirstName = "Ana", Email = "nije-email" };

        List<ValidationResult> errors = Validate(dto);

        Assert.Single(errors);
        Assert.Equal("Email nije u ispravnom formatu.", errors[0].ErrorMessage);
    }

    [Fact]
    public void Contact_WithBadPhone_IsInvalid()
    {
        ContactDto dto = new ContactDto { FirstName = "Ana", Phone = "abc" };

        List<ValidationResult> errors = Validate(dto);

        Assert.Single(errors);
        Assert.Equal("Telefon nije u ispravnom formatu.", errors[0].ErrorMessage);
    }
}
