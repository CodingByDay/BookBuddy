using System.ComponentModel.DataAnnotations;

namespace BookBuddy.Dtos;

/// ContactDto - podaci za kreiranje i izmenu kontakta, sa validacijom
public class ContactDto : IValidatableObject
{
    [Required(ErrorMessage = "Ime je obavezno.")]
    [MaxLength(50, ErrorMessage = "Ime može imati najviše 50 karaktera.")]
    public string FirstName { get; set; }

    [MaxLength(50, ErrorMessage = "Prezime može imati najviše 50 karaktera.")]
    public string LastName { get; set; }

    [RegularExpression(@"^\+?[0-9 /-]{6,20}$", ErrorMessage = "Telefon nije u ispravnom formatu.")]
    public string Phone { get; set; }

    [EmailAddress(ErrorMessage = "Email nije u ispravnom formatu.")]
    public string Email { get; set; }

    [MaxLength(300, ErrorMessage = "Napomena može imati najviše 300 karaktera.")]
    public string Note { get; set; }

    /// Validate - zahteva bar jedan nacin kontakta (telefon ili email)
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        List<ValidationResult> errors = new List<ValidationResult>();
        if (string.IsNullOrWhiteSpace(Phone) && string.IsNullOrWhiteSpace(Email))
        {
            errors.Add(new ValidationResult("Unesite telefon ili email.", new string[] { "Phone" }));
        }
        return errors;
    }
}
