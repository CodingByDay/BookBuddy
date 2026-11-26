namespace BookBuddy.Models;

/// Loan - jedna pozajmica primerka knjige jednom kontaktu
public class Loan
{
    public int Id { get; set; }
    public int CollectionItemId { get; set; }
    public CollectionItem CollectionItem { get; set; }
    public int ContactId { get; set; }
    public Contact Contact { get; set; }
    public DateTime LentOn { get; set; } = DateTime.Today;
    public DateTime? DueDate { get; set; }
    public DateTime? ReturnedOn { get; set; }
    public string Note { get; set; }

    /// IsActive - pozajmica je aktivna dok knjiga nije vracena
    public bool IsActive()
    {
        return ReturnedOn == null;
    }

    /// IsOverdue - aktivna pozajmica kojoj je rok prosao
    public bool IsOverdue()
    {
        if (!IsActive() || DueDate == null)
        {
            return false;
        }
        return DueDate.Value.Date < DateTime.Today;
    }
}
