using BookBuddy.Data;
using BookBuddy.Models;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Services;

/// LoanService - poslovna logika pozajmljivanja i vracanja knjiga
public class LoanService
{
    private readonly AppDbContext db;

    public LoanService(AppDbContext db)
    {
        this.db = db;
    }

    /// Lend - pozajmljuje dostupnu knjigu kontaktu i menja status knjige u Lent
    public Loan Lend(int userId, int itemId, int contactId, DateTime? dueDate, string note)
    {
        CollectionItem item = db.CollectionItems.FirstOrDefault(i => i.Id == itemId && i.UserId == userId);
        if (item == null)
        {
            throw new NotFoundException("Knjiga nije pronađena u vašoj kolekciji.");
        }

        Contact contact = db.Contacts.FirstOrDefault(c => c.Id == contactId && c.UserId == userId);
        if (contact == null)
        {
            throw new NotFoundException("Kontakt nije pronađen.");
        }

        if (item.Status != CopyStatus.Available)
        {
            throw new BusinessRuleException("Knjiga je već pozajmljena ili označena kao izgubljena.");
        }

        if (dueDate != null && dueDate.Value.Date < DateTime.Today)
        {
            throw new BusinessRuleException("Rok za vraćanje ne može biti u prošlosti.");
        }

        Loan loan = new Loan();
        loan.CollectionItemId = item.Id;
        loan.ContactId = contact.Id;
        loan.LentOn = DateTime.Today;
        loan.DueDate = dueDate;
        loan.Note = note;

        item.Status = CopyStatus.Lent;
        db.Loans.Add(loan);
        db.SaveChanges();
        return loan;
    }

    /// Return - belezi datum vracanja i vraca knjigu u status Available
    public void Return(int userId, int loanId)
    {
        Loan loan = db.Loans
            .Include(l => l.CollectionItem)
            .FirstOrDefault(l => l.Id == loanId && l.CollectionItem.UserId == userId);
        if (loan == null)
        {
            throw new NotFoundException("Pozajmica nije pronađena.");
        }

        if (loan.ReturnedOn != null)
        {
            throw new BusinessRuleException("Knjiga je već vraćena.");
        }

        loan.ReturnedOn = DateTime.Today;
        loan.CollectionItem.Status = CopyStatus.Available;
        db.SaveChanges();
    }
}
