using System.Security.Claims;
using BookBuddy.Data;
using BookBuddy.Dtos;
using BookBuddy.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookBuddy.Controllers;

/// AdminController - upravljanje katalogom knjiga i korisnickim nalozima (samo za ulogu Admin)
[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext db;

    public AdminController(AppDbContext db)
    {
        this.db = db;
    }

    /// Index - katalog knjiga i lista korisnika
    public IActionResult Index()
    {
        ViewBag.Users = db.Users.OrderBy(u => u.Username).ToList();
        List<Book> books = db.Books.OrderBy(b => b.Title).ToList();
        return View(books);
    }

    /// EditBook - forma za izmenu knjige u katalogu
    [HttpGet]
    public IActionResult EditBook(int id)
    {
        Book book = db.Books.Find(id);
        if (book == null)
        {
            return NotFound();
        }

        BookDto dto = new BookDto();
        dto.Title = book.Title;
        dto.Author = book.Author;
        dto.Isbn13 = book.Isbn13;
        dto.Pages = book.Pages;
        dto.PublishedYear = book.PublishedYear;
        dto.Publisher = book.Publisher;

        ViewBag.Id = id;
        return View(dto);
    }

    /// EditBook - cuva izmene knjige
    [HttpPost]
    public IActionResult EditBook(int id, BookDto dto)
    {
        Book book = db.Books.Find(id);
        if (book == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Id = id;
            return View(dto);
        }

        book.Title = dto.Title;
        book.Author = dto.Author;
        book.Isbn13 = dto.Isbn13;
        book.Pages = dto.Pages;
        book.PublishedYear = dto.PublishedYear;
        book.Publisher = dto.Publisher;
        db.SaveChanges();

        TempData["Success"] = "Knjiga je izmenjena.";
        return RedirectToAction("Index");
    }

    /// DeleteBook - brise knjigu koja nije ni u jednoj kolekciji
    [HttpPost]
    public IActionResult DeleteBook(int id)
    {
        Book book = db.Books.Find(id);
        if (book == null)
        {
            return NotFound();
        }

        if (db.CollectionItems.Any(i => i.BookId == id))
        {
            TempData["Error"] = "Knjiga je u nečijoj kolekciji i ne može se obrisati.";
            return RedirectToAction("Index");
        }

        db.Books.Remove(book);
        db.SaveChanges();
        TempData["Success"] = "Knjiga je obrisana.";
        return RedirectToAction("Index");
    }

    /// DeleteUser - trajno brise korisnika i sve njegove podatke
    [HttpPost]
    public IActionResult DeleteUser(int id)
    {
        int currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        if (id == currentUserId)
        {
            TempData["Error"] = "Ne možete obrisati sopstveni nalog.";
            return RedirectToAction("Index");
        }

        User user = db.Users.Find(id);
        if (user == null)
        {
            return NotFound();
        }

        db.Users.Remove(user);
        db.SaveChanges();
        TempData["Success"] = "Korisnik je obrisan.";
        return RedirectToAction("Index");
    }
}
