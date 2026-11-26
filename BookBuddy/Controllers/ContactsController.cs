using System.Security.Claims;
using BookBuddy.Data;
using BookBuddy.Dtos;
using BookBuddy.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Controllers;

/// ContactsController - adresar osoba kojima korisnik pozajmljuje knjige
[Authorize]
public class ContactsController : Controller
{
    private readonly AppDbContext db;

    public ContactsController(AppDbContext db)
    {
        this.db = db;
    }

    /// GetUserId - Id ulogovanog korisnika procitan iz kolacica
    private int GetUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
    }

    /// Index - svi kontakti korisnika sa brojem aktivnih pozajmica
    public IActionResult Index()
    {
        int userId = GetUserId();
        List<Contact> contacts = db.Contacts
            .Include(c => c.Loans)
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.FirstName)
            .ToList();

        Dictionary<int, int> activeLoans = new Dictionary<int, int>();
        foreach (Contact contact in contacts)
        {
            int count = 0;
            foreach (Loan loan in contact.Loans)
            {
                if (loan.IsActive())
                {
                    count++;
                }
            }
            activeLoans[contact.Id] = count;
        }

        ViewBag.ActiveLoans = activeLoans;
        return View(contacts);
    }

    /// Create - prikazuje praznu formu za novi kontakt
    [HttpGet]
    public IActionResult Create()
    {
        return View("Form", new ContactDto());
    }

    /// Create - cuva novi kontakt (validacija je u ContactDto)
    [HttpPost]
    public IActionResult Create(ContactDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", dto);
        }

        Contact contact = new Contact();
        contact.UserId = GetUserId();
        CopyToContact(dto, contact);
        db.Contacts.Add(contact);
        db.SaveChanges();

        TempData["Success"] = "Kontakt je sačuvan.";
        return RedirectToAction("Index");
    }

    /// Edit - forma popunjena podacima kontakta, ispod nje istorija pozajmica
    [HttpGet]
    public IActionResult Edit(int id)
    {
        Contact contact = FindContact(id);
        if (contact == null)
        {
            return NotFound();
        }

        ContactDto dto = new ContactDto();
        dto.FirstName = contact.FirstName;
        dto.LastName = contact.LastName;
        dto.Phone = contact.Phone;
        dto.Email = contact.Email;
        dto.Note = contact.Note;

        ViewBag.Id = id;
        ViewBag.Loans = LoadLoans(id);
        return View("Form", dto);
    }

    /// Edit - cuva izmene kontakta
    [HttpPost]
    public IActionResult Edit(int id, ContactDto dto)
    {
        Contact contact = FindContact(id);
        if (contact == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Id = id;
            ViewBag.Loans = LoadLoans(id);
            return View("Form", dto);
        }

        CopyToContact(dto, contact);
        db.SaveChanges();

        TempData["Success"] = "Kontakt je izmenjen.";
        return RedirectToAction("Index");
    }

    /// Delete - brise kontakt; odbija ako kontakt ima aktivnu pozajmicu
    [HttpPost]
    public IActionResult Delete(int id)
    {
        Contact contact = FindContact(id);
        if (contact == null)
        {
            return NotFound();
        }

        if (db.Loans.Any(l => l.ContactId == id && l.ReturnedOn == null))
        {
            TempData["Error"] = "Kontakt ima aktivnu pozajmicu i ne može se obrisati.";
            return RedirectToAction("Index");
        }

        db.Contacts.Remove(contact);
        db.SaveChanges();
        TempData["Success"] = "Kontakt je obrisan.";
        return RedirectToAction("Index");
    }

    /// FindContact - kontakt sa datim Id-jem, samo ako pripada ulogovanom korisniku
    private Contact FindContact(int id)
    {
        int userId = GetUserId();
        return db.Contacts.FirstOrDefault(c => c.Id == id && c.UserId == userId);
    }

    /// LoadLoans - pozajmice kontakta sa naslovima knjiga, najnovije prve
    private List<Loan> LoadLoans(int contactId)
    {
        return db.Loans
            .Include(l => l.CollectionItem).ThenInclude(i => i.Book)
            .Where(l => l.ContactId == contactId)
            .OrderByDescending(l => l.LentOn)
            .ToList();
    }

    /// CopyToContact - prepisuje podatke iz forme u kontakt
    private void CopyToContact(ContactDto dto, Contact contact)
    {
        contact.FirstName = dto.FirstName;
        contact.LastName = dto.LastName;
        if (contact.LastName == null)
        {
            contact.LastName = "";
        }
        contact.Phone = dto.Phone;
        contact.Email = dto.Email;
        contact.Note = dto.Note;
    }
}
