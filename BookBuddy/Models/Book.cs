using System.ComponentModel.DataAnnotations;

namespace BookBuddy.Models;

/// Book - knjiga u zajednickom katalogu, deli je vise korisnika
public class Book
{
    public int Id { get; set; }

    [Required]
    public string Title { get; set; } = "";

    [Required]
    public string Author { get; set; } = "";

    public string Isbn13 { get; set; }
    public int? Pages { get; set; }
    public int? PublishedYear { get; set; }
    public string Publisher { get; set; }
    public string CoverUrl { get; set; }
    public string GoodreadsId { get; set; }
}
