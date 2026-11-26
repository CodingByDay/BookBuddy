using System.ComponentModel.DataAnnotations;
using BookBuddy.Models;

namespace BookBuddy.Dtos;

/// AddToCollectionDto - dodavanje knjige iz kataloga (BookId) ili rucni unos (naslov, autor, ISBN)
public class AddToCollectionDto
{
    public int? BookId { get; set; }

    [MaxLength(200)]
    public string Title { get; set; }

    [MaxLength(150)]
    public string Author { get; set; }

    public string Isbn { get; set; }

    [MaxLength(100)]
    public string Location { get; set; }

    public BookCondition Condition { get; set; } = BookCondition.Good;

    public bool IsRead { get; set; }

    [MaxLength(500)]
    public string Notes { get; set; }
}

/// UpdateCollectionItemDto - izmena lokacije, stanja, procitanosti, napomene i statusa (Dostupna/Izgubljena)
public class UpdateCollectionItemDto
{
    [MaxLength(100)]
    public string Location { get; set; }

    public BookCondition Condition { get; set; } = BookCondition.Good;

    public bool IsRead { get; set; }

    [MaxLength(500)]
    public string Notes { get; set; }

    public CopyStatus? Status { get; set; }
}

/// BookDto - izmena knjige u katalogu (administrator)
public class BookDto
{
    [Required(ErrorMessage = "Naslov je obavezan.")]
    [MaxLength(200)]
    public string Title { get; set; }

    [Required(ErrorMessage = "Autor je obavezan.")]
    [MaxLength(150)]
    public string Author { get; set; }

    public string Isbn13 { get; set; }

    [Range(1, 20000, ErrorMessage = "Broj strana nije ispravan.")]
    public int? Pages { get; set; }

    [Range(0, 2100, ErrorMessage = "Godina nije ispravna.")]
    public int? PublishedYear { get; set; }

    [MaxLength(150)]
    public string Publisher { get; set; }
}
