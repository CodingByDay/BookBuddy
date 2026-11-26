using System.ComponentModel.DataAnnotations;

namespace BookBuddy.Models;

/// ImportLog - zapis o jednom uvozu sa Goodreads-a
public class ImportLog
{
    public int Id { get; set; }
    public int UserId { get; set; }

    [Required]
    public string FileName { get; set; } = "";

    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;
    public int TotalRows { get; set; }
    public int ImportedCount { get; set; }
    public int SkippedCount { get; set; }
}
