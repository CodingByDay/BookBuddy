namespace BookBuddy.Models;

/// CollectionItem - primerak knjige koji poseduje odredjeni korisnik
public class CollectionItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; }
    public int BookId { get; set; }
    public Book Book { get; set; }
    public CopyStatus Status { get; set; } = CopyStatus.Available;
    public BookCondition Condition { get; set; } = BookCondition.Good;
    public string Location { get; set; }
    public bool IsRead { get; set; }
    public DateTime? AcquiredOn { get; set; }
    public string Notes { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public List<Loan> Loans { get; set; } = new List<Loan>();
}
