using System.ComponentModel.DataAnnotations;

namespace BookBuddy.Dtos;

/// RegisterDto - podaci iz forme za registraciju
public class RegisterDto
{
    [Required(ErrorMessage = "Korisničko ime je obavezno.")]
    [MaxLength(50)]
    public string Username { get; set; }

    [Required(ErrorMessage = "Email je obavezan.")]
    [EmailAddress(ErrorMessage = "Email nije u ispravnom formatu.")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Lozinka je obavezna.")]
    public string Password { get; set; }

    [Compare("Password", ErrorMessage = "Lozinke se ne poklapaju.")]
    public string ConfirmPassword { get; set; }
}

/// LoginDto - podaci iz forme za prijavu
public class LoginDto
{
    [Required(ErrorMessage = "Email je obavezan.")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Lozinka je obavezna.")]
    public string Password { get; set; }
}

/// ChangePasswordDto - stara i nova lozinka
public class ChangePasswordDto
{
    [Required(ErrorMessage = "Unesite trenutnu lozinku.")]
    public string OldPassword { get; set; }

    [Required(ErrorMessage = "Unesite novu lozinku.")]
    public string NewPassword { get; set; }

    [Compare("NewPassword", ErrorMessage = "Nove lozinke se ne poklapaju.")]
    public string ConfirmNewPassword { get; set; }
}
