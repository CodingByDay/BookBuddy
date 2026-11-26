using System.Security.Claims;
using BookBuddy.Data;
using BookBuddy.Dtos;
using BookBuddy.Models;
using BookBuddy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Controllers;

/// CollectionController - kolekcija knjiga: pregled, dodavanje, uvoz, izmena, pozajmljivanje i vracanje
[Authorize]
public class CollectionController : Controller
{
    private readonly AppDbContext db;
    private readonly LoanService loanService;
    private readonly GoodreadsImportService importService;

    public CollectionController(AppDbContext db, LoanService loanService, GoodreadsImportService importService)
    {
        this.db = db;
        this.loanService = loanService;
        this.importService = importService;
    }

    /// GetUserId - Id ulogovanog korisnika procitan iz kolacica
    private int GetUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
    }

    /// Index - lista knjiga uz filter i pretragu, forma za dodavanje i forma za uvoz sa istorijom
    public IActionResult Index(CopyStatus? status, string search)
    {
        int userId = GetUserId();

        IQueryable<CollectionItem> query = db.CollectionItems
            .Include(i => i.Book)
            .Where(i => i.UserId == userId);

        if (status != null)
        {
            query = query.Where(i => i.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(i => EF.Functions.Like(i.Book.Title, "%" + search + "%")
                                  || EF.Functions.Like(i.Book.Author, "%" + search + "%"));
        }

        ViewBag.Status = status;
        ViewBag.Search = search;
        ViewBag.Books = db.Books.OrderBy(b => b.Title).ToList();
        ViewBag.ImportLogs = db.ImportLogs
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.ImportedAt)
            .ToList();

        List<CollectionItem> items = query.OrderBy(i => i.Book.Title).ToList();
        return View(items);
    }

    /// Details - detalji primerka, forma za izmenu, forma za pozajmljivanje i istorija pozajmica
    public IActionResult Details(int id)
    {
        int userId = GetUserId();

        CollectionItem item = db.CollectionItems
            .Include(i => i.Book)
            .FirstOrDefault(i => i.Id == id && i.UserId == userId);
        if (item == null)
        {
            return NotFound();
        }

        List<Loan> loans = db.Loans
            .Include(l => l.Contact)
            .Where(l => l.CollectionItemId == id)
            .OrderByDescending(l => l.LentOn)
            .ToList();

        Loan activeLoan = null;
        foreach (Loan loan in loans)
        {
            if (loan.IsActive())
            {
                activeLoan = loan;
            }
        }

        ViewBag.Loans = loans;
        ViewBag.ActiveLoan = activeLoan;
        ViewBag.Contacts = db.Contacts
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.FirstName)
            .ToList();
        return View(item);
    }

    /// Add - dodaje knjigu iz kataloga (BookId) ili rucno unetu knjigu (naslov i autor)
    [HttpPost]
    public IActionResult Add(AddToCollectionDto dto)
    {
        int userId = GetUserId();
        Book book = null;

        if (dto.BookId != null)
        {
            book = db.Books.Find(dto.BookId);
        }
        else if (!string.IsNullOrWhiteSpace(dto.Title) && !string.IsNullOrWhiteSpace(dto.Author))
        {
            string isbn = GoodreadsImportService.CleanIsbn(dto.Isbn);
            if (isbn != null)
            {
                book = db.Books.FirstOrDefault(b => b.Isbn13 == isbn);
            }
            if (book == null)
            {
                book = db.Books.FirstOrDefault(b => b.Title == dto.Title && b.Author == dto.Author);
            }
            if (book == null)
            {
                book = new Book();
                book.Title = dto.Title;
                book.Author = dto.Author;
                book.Isbn13 = isbn;
            }
        }

        if (!ModelState.IsValid || book == null)
        {
            TempData["Error"] = "Izaberite knjigu iz kataloga ili unesite naslov i autora.";
            return RedirectToAction("Index");
        }
        if (db.CollectionItems.Any(i => i.UserId == userId && i.BookId == book.Id))
        {
            TempData["Error"] = "Ova knjiga je već u vašoj kolekciji.";
            return RedirectToAction("Index");
        }

        CollectionItem item = new CollectionItem();
        item.UserId = userId;
        item.Book = book;
        item.Location = dto.Location;
        item.Condition = dto.Condition;
        item.IsRead = dto.IsRead;
        item.Notes = dto.Notes;
        db.CollectionItems.Add(item);
        db.SaveChanges();

        TempData["Success"] = "Knjiga je dodata u kolekciju.";
        return RedirectToAction("Details", new { id = item.Id });
    }

    /// Import - prima Goodreads CSV fajl (do 5 MB) i uvozi knjige u kolekciju
    [HttpPost]
    public IActionResult Import(IFormFile file, bool onlyOwned)
    {
        if (file == null || !file.FileName.ToLower().EndsWith(".csv") || file.Length > 5000000)
        {
            TempData["Error"] = "Izaberite CSV fajl izvezen sa Goodreads-a (do 5 MB).";
            return RedirectToAction("Index");
        }

        ImportResult result;
        using (Stream stream = file.OpenReadStream())
        {
            result = importService.Import(GetUserId(), stream, file.FileName, onlyOwned);
        }

        TempData["Success"] = "Uvezeno: " + result.Imported + " · Preskočeno: " + result.Skipped + " · Ukupno redova: " + result.Total;
        return RedirectToAction("Index");
    }

    /// Edit - menja lokaciju, stanje, procitanost, napomenu i status (Dostupna ili Izgubljena)
    [HttpPost]
    public IActionResult Edit(int id, UpdateCollectionItemDto dto)
    {
        int userId = GetUserId();
        CollectionItem item = db.CollectionItems.FirstOrDefault(i => i.Id == id && i.UserId == userId);
        if (item == null)
        {
            return NotFound();
        }

        item.Location = dto.Location;
        item.Condition = dto.Condition;
        item.IsRead = dto.IsRead;
        item.Notes = dto.Notes;

        bool statusAllowed = dto.Status == CopyStatus.Available || dto.Status == CopyStatus.Lost;
        if (item.Status != CopyStatus.Lent && statusAllowed)
        {
            item.Status = dto.Status.Value;
        }

        db.SaveChanges();
        TempData["Success"] = "Izmene su sačuvane.";
        return RedirectToAction("Details", new { id = id });
    }

    /// Delete - uklanja knjigu iz kolekcije; pozajmljena knjiga se ne moze obrisati
    [HttpPost]
    public IActionResult Delete(int id)
    {
        int userId = GetUserId();
        CollectionItem item = db.CollectionItems.FirstOrDefault(i => i.Id == id && i.UserId == userId);
        if (item == null)
        {
            return NotFound();
        }

        if (item.Status == CopyStatus.Lent)
        {
            TempData["Error"] = "Knjiga je trenutno pozajmljena i ne može se obrisati.";
            return RedirectToAction("Details", new { id = id });
        }

        db.CollectionItems.Remove(item);
        db.SaveChanges();
        TempData["Success"] = "Knjiga je uklonjena iz kolekcije.";
        return RedirectToAction("Index");
    }

    /// Lend - pozajmljuje knjigu kontaktu (pravila su u LoanService)
    [HttpPost]
    public IActionResult Lend(LendDto dto)
    {
        try
        {
            loanService.Lend(GetUserId(), dto.CollectionItemId, dto.ContactId, dto.DueDate, dto.Note);
            TempData["Success"] = "Knjiga je pozajmljena.";
        }
        catch (NotFoundException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (BusinessRuleException e)
        {
            TempData["Error"] = e.Message;
        }
        return RedirectToAction("Details", new { id = dto.CollectionItemId });
    }

    /// Return - oznacava pozajmicu kao vracenu i vraca korisnika na stranu sa koje je dosao
    [HttpPost]
    public IActionResult Return(int loanId, string returnUrl)
    {
        try
        {
            loanService.Return(GetUserId(), loanId);
            TempData["Success"] = "Knjiga je vraćena.";
        }
        catch (NotFoundException e)
        {
            TempData["Error"] = e.Message;
        }
        catch (BusinessRuleException e)
        {
            TempData["Error"] = e.Message;
        }

        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Home");
    }
}
