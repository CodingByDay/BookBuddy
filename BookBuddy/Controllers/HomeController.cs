using System.Security.Claims;
using BookBuddy.Data;
using BookBuddy.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Controllers;

/// HomeController - pocetna strana: katalog za goste, kontrolna tabla i aktivne pozajmice za ulogovane
public class HomeController : Controller
{
    private readonly AppDbContext db;

    public HomeController(AppDbContext db)
    {
        this.db = db;
    }

    /// Index - gostu prikazuje katalog, ulogovanom brojace i aktivne pozajmice (zakasnele prve)
    public IActionResult Index()
    {
        if (!User.Identity.IsAuthenticated)
        {
            ViewBag.Books = db.Books.OrderBy(b => b.Title).ToList();
            return View(new List<Loan>());
        }

        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

        List<CollectionItem> items = db.CollectionItems
            .Where(i => i.UserId == userId)
            .ToList();

        List<Loan> loans = db.Loans
            .Include(l => l.CollectionItem).ThenInclude(i => i.Book)
            .Include(l => l.Contact)
            .Where(l => l.CollectionItem.UserId == userId)
            .OrderBy(l => l.DueDate)
            .ToList();

        int available = 0;
        int lent = 0;
        foreach (CollectionItem item in items)
        {
            if (item.Status == CopyStatus.Available)
            {
                available++;
            }
            else if (item.Status == CopyStatus.Lent)
            {
                lent++;
            }
        }

        List<Loan> overdueLoans = new List<Loan>();
        List<Loan> otherActiveLoans = new List<Loan>();
        Dictionary<string, int> loansPerContact = new Dictionary<string, int>();
        foreach (Loan loan in loans)
        {
            if (loan.IsOverdue())
            {
                overdueLoans.Add(loan);
            }
            else if (loan.IsActive())
            {
                otherActiveLoans.Add(loan);
            }

            string name = loan.Contact.FullName();
            if (loansPerContact.ContainsKey(name))
            {
                loansPerContact[name] = loansPerContact[name] + 1;
            }
            else
            {
                loansPerContact[name] = 1;
            }
        }

        string topBorrower = null;
        int topCount = 0;
        foreach (KeyValuePair<string, int> pair in loansPerContact)
        {
            if (pair.Value > topCount)
            {
                topBorrower = pair.Key;
                topCount = pair.Value;
            }
        }

        ViewBag.Total = items.Count;
        ViewBag.Available = available;
        ViewBag.Lent = lent;
        ViewBag.Overdue = overdueLoans.Count;
        if (topBorrower != null)
        {
            ViewBag.TopBorrower = topBorrower + " (" + topCount + " pozajmica)";
        }

        List<Loan> activeLoans = new List<Loan>();
        activeLoans.AddRange(overdueLoans);
        activeLoans.AddRange(otherActiveLoans);
        return View(activeLoans);
    }
}
