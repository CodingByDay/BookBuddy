# BookBuddy – step-by-step build guide (adapted to this solution)

This is the implementation part of `BookBuddy_Project_Guide.pdf`, rewritten for **the solution that already exists**:

| PDF guide said | This solution uses |
|---|---|
| `src/BookBuddy.Web/` | `BookBuddy/` (the project Visual Studio created) |
| `tests/BookBuddy.Tests/`, `tests/BookBuddy.UiTests/` | `BookBuddy.Tests/`, `BookBuddy.UiTests/` next to it |
| `BookBuddy.sln` | `BookBuddy.slnx` (already exists) |
| namespaces `BookBuddy.Web.Models`, `BookBuddy.Web.Data` ... | `BookBuddy.Models`, `BookBuddy.Data`, `BookBuddy.Services`, `BookBuddy.Dtos`, `BookBuddy.Controllers` |
| port 5080 via `--urls` | port 5080 set in `launchSettings.json`, so F5 in Visual Studio matches the Selenium tests |

Other fixes compared to the PDF:
- **Selenium CSV path:** it goes up 4 folders instead of 5, because there is no `tests/` folder.
- **Goodreads import:** a CSV that lists the same book twice crashed on the unique index. It now skips the duplicate.
- **Missing code is now included:** `RegisterDto`, `LoginDto`, `ChangePasswordDto`, `ChangePassword`, `DbSeeder`.
- **Unit test:** the `LoanServiceTests` line that was cut off in the PDF is complete.
- **`.gitignore`:** also ignores the SQLite side files (`*.db-shm`, `*.db-wal`).

Requirements, UML/ER diagrams, Jira, the final document and the defense questions (PDF sections 0–4 and 10–13) need no changes. Use them as they are.

**Root folder** (where `BookBuddy.slnx` is) in all commands below:
`d:\University Masters degree\Semester 1\Software engineering\BookBuddy\BookBuddy`

---

## Target structure

```
BookBuddy/                      <- solution root, git repo root
  BookBuddy.slnx
  README.md
  BUILD_GUIDE.md
  docs/                         diagrams, sample_goodreads.csv, screenshots, the PDF
  BookBuddy/                    <- the web app
    Program.cs
    appsettings.json
    Properties/launchSettings.json
    Models/       User, Book, CollectionItem, Contact, Loan, ImportLog, Enums
    Data/         AppDbContext, DbSeeder, Migrations/
    Dtos/         AuthDtos, ContactDto, LendDto, ImportResult
    Services/     Exceptions, LoanService, GoodreadsImportService
    Controllers/  Auth, Books, Collection, Contacts, Loans, Import, Dashboard, Admin
    wwwroot/      *.html, css/site.css, js/*.js
  BookBuddy.Tests/              xUnit unit tests
  BookBuddy.UiTests/            Selenium tests
```

---

## Step 1 – Git and tooling (once, one person)

Open PowerShell in the **root folder**:

```powershell
git init
dotnet new gitignore
Add-Content .gitignore "`n*.db`n*.db-shm`n*.db-wal"
mkdir docs
Move-Item BookBuddy_Project_Guide.pdf docs/
dotnet tool install --global dotnet-ef
```

Then create the public GitHub repo `BookBuddy`, add teammates, and push (PDF section 2.3: protect `main`, branch per story `feature/BB-12-...`).

## Step 2 – Test projects

Still in the **root folder**:

```powershell
dotnet new xunit -n BookBuddy.Tests   -o BookBuddy.Tests
dotnet new xunit -n BookBuddy.UiTests -o BookBuddy.UiTests
dotnet sln BookBuddy.slnx add BookBuddy.Tests/BookBuddy.Tests.csproj BookBuddy.UiTests/BookBuddy.UiTests.csproj
dotnet add BookBuddy.Tests reference BookBuddy/BookBuddy.csproj
dotnet add BookBuddy.UiTests package Selenium.WebDriver
dotnet add BookBuddy.UiTests package Selenium.Support
```

Delete the generated `UnitTest1.cs` in both test projects.

## Step 3 – NuGet packages for the web app

```powershell
cd BookBuddy
dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 10.0.15
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.0.15
dotnet add package CsvHelper --version 33.1.0
cd ..
dotnet tool update --global dotnet-ef --version 10.0.15 --allow-downgrade
```

> Pin EF Core to **10.x**. Without `--version`, NuGet picks EF Core 11, which only supports .NET 11 and fails with error NU1202.
> Pin CsvHelper to **33.x**. Version 34 is a full API rewrite, and the guide's `CsvConfiguration` and `[Name]` code no longer compiles against it.
> Teammates who clone the repo don't need these commands: `dotnet restore` (or opening the solution in Visual Studio) installs everything. They only need the `dotnet-ef` tool line.

## Step 4 – Configuration

**`BookBuddy/appsettings.json`** – add the connection string:

```json
{
  "ConnectionStrings": { "Default": "Data Source=bookbuddy.db" },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

**`BookBuddy/Properties/launchSettings.json`** – in the `http` profile change
`"applicationUrl": "http://localhost:5268"` to `"applicationUrl": "http://localhost:5080"`.
Run with the **http** profile (Visual Studio dropdown next to the green ▶).

## Step 5 – Models (`BookBuddy/Models/`, one file per class)

**Enums.cs**
```csharp
namespace BookBuddy.Models;

public enum CopyStatus { Available, Lent, Lost }

public enum BookCondition { New, Good, Worn, Damaged }
```

**User.cs**
```csharp
namespace BookBuddy.Models;

/// User - registrovani korisnik aplikacije (uloga User ili Admin)
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "User";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<CollectionItem> CollectionItems { get; set; } = new();
}
```

**Book.cs**
```csharp
namespace BookBuddy.Models;

/// Book - knjiga u zajednickom katalogu, deli je vise korisnika
public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string? Isbn13 { get; set; }
    public int? Pages { get; set; }
    public int? PublishedYear { get; set; }
    public string? Publisher { get; set; }
    public string? CoverUrl { get; set; }
    public string? GoodreadsId { get; set; }
}
```

**CollectionItem.cs**
```csharp
namespace BookBuddy.Models;

/// CollectionItem - primerak knjige koji poseduje odredjeni korisnik
public class CollectionItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int BookId { get; set; }
    public Book? Book { get; set; }
    public CopyStatus Status { get; set; } = CopyStatus.Available;
    public BookCondition Condition { get; set; } = BookCondition.Good;
    public string? Location { get; set; }
    public bool IsRead { get; set; }
    public DateTime? AcquiredOn { get; set; }
    public string? Notes { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public List<Loan> Loans { get; set; } = new();
}
```

**Contact.cs**
```csharp
namespace BookBuddy.Models;

/// Contact - osoba kojoj korisnik pozajmljuje knjige (nije korisnik aplikacije)
public class Contact
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Loan> Loans { get; set; } = new();
}
```

**Loan.cs**
```csharp
namespace BookBuddy.Models;

/// Loan - jedna pozajmica primerka knjige jednom kontaktu
public class Loan
{
    public int Id { get; set; }
    public int CollectionItemId { get; set; }
    public CollectionItem? CollectionItem { get; set; }
    public int ContactId { get; set; }
    public Contact? Contact { get; set; }
    public DateTime LentOn { get; set; } = DateTime.Today;
    public DateTime? DueDate { get; set; }
    public DateTime? ReturnedOn { get; set; }
    public string? Note { get; set; }
}
```

**ImportLog.cs**
```csharp
namespace BookBuddy.Models;

/// ImportLog - zapis o jednom uvozu sa Goodreads-a
public class ImportLog
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string FileName { get; set; } = "";
    public DateTime ImportedAt { get; set; } = DateTime.UtcNow;
    public int TotalRows { get; set; }
    public int ImportedCount { get; set; }
    public int SkippedCount { get; set; }
}
```

## Step 6 – DbContext and seeder (`BookBuddy/Data/`)

**AppDbContext.cs**
```csharp
using BookBuddy.Models;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Data;

/// AppDbContext - EF Core kontekst; definise tabele, indekse i relacije
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<CollectionItem> CollectionItems => Set<CollectionItem>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<ImportLog> ImportLogs => Set<ImportLog>();

    /// OnModelCreating - jedinstveni indeksi, konverzija enum-a u tekst i strani kljucevi
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Book>().HasIndex(x => x.Isbn13).IsUnique();
        b.Entity<CollectionItem>().HasIndex(x => new { x.UserId, x.BookId }).IsUnique();
        b.Entity<CollectionItem>().Property(x => x.Status).HasConversion<string>();
        b.Entity<CollectionItem>().Property(x => x.Condition).HasConversion<string>();
        b.Entity<Contact>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
        b.Entity<ImportLog>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}
```

**DbSeeder.cs** (the PDF only described this; the demo and Selenium tests depend on it)
```csharp
using BookBuddy.Models;
using Microsoft.AspNetCore.Identity;

namespace BookBuddy.Data;

/// DbSeeder - puni praznu bazu demo podacima (admin, test korisnik, knjige, kontakti, pozajmice)
public static class DbSeeder
{
    /// Seed - izvrsava se samo kada tabela Users nema nijedan red
    public static void Seed(AppDbContext db, IPasswordHasher<User> hasher)
    {
        if (db.Users.Any()) return;

        var admin = new User { Username = "admin", Email = "admin@bookbuddy.rs", Role = "Admin" };
        admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");
        var test = new User { Username = "test", Email = "test@bookbuddy.rs" };
        test.PasswordHash = hasher.HashPassword(test, "Test123!");
        db.Users.AddRange(admin, test);

        var books = new List<Book>
        {
            NewBook("1984", "George Orwell", "9780451524935"),
            NewBook("Animal Farm", "George Orwell", "9780451526342"),
            NewBook("To Kill a Mockingbird", "Harper Lee", "9780061120084"),
            NewBook("The Great Gatsby", "F. Scott Fitzgerald", "9780743273565"),
            NewBook("Pride and Prejudice", "Jane Austen", "9780141439518"),
            NewBook("The Hobbit", "J.R.R. Tolkien", "9780547928227"),
            NewBook("The Catcher in the Rye", "J.D. Salinger", "9780316769488"),
            NewBook("Brave New World", "Aldous Huxley", "9780060850524"),
            NewBook("Fahrenheit 451", "Ray Bradbury", "9781451673319"),
            NewBook("The Alchemist", "Paulo Coelho", "9780062315007"),
            NewBook("Sapiens", "Yuval Noah Harari", "9780062316097"),
            NewBook("Dune", "Frank Herbert", "9780441172719"),
            NewBook("The Little Prince", "Antoine de Saint-Exupéry", "9780156012195"),
            NewBook("Crime and Punishment", "Fyodor Dostoevsky", "9780143058144"),
            NewBook("The Bridge on the Drina", "Ivo Andrić", "9780226020457")
        };
        db.Books.AddRange(books);
        db.SaveChanges();

        var items = books.Take(8).Select((book, i) => new CollectionItem
        {
            UserId = test.Id,
            BookId = book.Id,
            Location = i < 4 ? "Dnevna soba, polica 1" : "Spavaća soba, polica 2",
            IsRead = i % 2 == 0
        }).ToList();
        db.CollectionItems.AddRange(items);

        var marko = new Contact { UserId = test.Id, FirstName = "Marko", LastName = "Marković", Phone = "0641234567", Email = "marko@example.com" };
        var jelena = new Contact { UserId = test.Id, FirstName = "Jelena", LastName = "Jovanović", Email = "jelena@example.com" };
        db.Contacts.AddRange(marko, jelena);
        db.SaveChanges();

        items[0].Status = CopyStatus.Lent;
        items[1].Status = CopyStatus.Lent;
        db.Loans.AddRange(
            new Loan { CollectionItemId = items[0].Id, ContactId = marko.Id, LentOn = DateTime.Today.AddDays(-10), DueDate = DateTime.Today.AddDays(20) },
            new Loan { CollectionItemId = items[1].Id, ContactId = jelena.Id, LentOn = DateTime.Today.AddDays(-45), DueDate = DateTime.Today.AddDays(-15) });
        db.SaveChanges();
    }

    /// NewBook - pravi knjigu sa Open Library naslovnicom po ISBN-u
    private static Book NewBook(string title, string author, string isbn) => new()
    {
        Title = title,
        Author = author,
        Isbn13 = isbn,
        CoverUrl = $"https://covers.openlibrary.org/b/isbn/{isbn}-M.jpg"
    };
}
```

## Step 7 – DTOs (`BookBuddy/Dtos/`)

**AuthDtos.cs**
```csharp
using System.ComponentModel.DataAnnotations;

namespace BookBuddy.Dtos;

/// RegisterDto - podaci za registraciju
public class RegisterDto
{
    [Required(ErrorMessage = "Korisničko ime je obavezno."), MaxLength(50)]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Email je obavezan."), EmailAddress(ErrorMessage = "Email nije u ispravnom formatu.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Lozinka je obavezna.")]
    public string Password { get; set; } = "";
}

/// LoginDto - podaci za prijavu
public class LoginDto
{
    [Required] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

/// ChangePasswordDto - stara i nova lozinka
public class ChangePasswordDto
{
    [Required] public string OldPassword { get; set; } = "";
    [Required] public string NewPassword { get; set; } = "";
}
```

**ContactDto.cs**: same as PDF section 5.7, only change the namespace to `namespace BookBuddy.Dtos;`.

**LendDto.cs**
```csharp
namespace BookBuddy.Dtos;

public record LendDto(int CollectionItemId, int ContactId, DateTime? DueDate, string? Note);

public record ImportResult(int Total, int Imported, int Skipped);
```

## Step 8 – Services (`BookBuddy/Services/`)

**Exceptions.cs**
```csharp
namespace BookBuddy.Services;

/// NotFoundException - trazeni zapis ne postoji ili ne pripada korisniku
public class NotFoundException(string message) : Exception(message);

/// BusinessRuleException - akcija krsi poslovno pravilo (npr. knjiga je vec pozajmljena)
public class BusinessRuleException(string message) : Exception(message);
```

**LoanService.cs**: copy from PDF section 6 and change only the top:
```csharp
using BookBuddy.Data;
using BookBuddy.Models;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Services;
```

**GoodreadsImportService.cs**: copy from PDF section 7.2, change the `using` lines and namespace to:
```csharp
using System.Globalization;
using BookBuddy.Data;
using BookBuddy.Dtos;
using BookBuddy.Models;
using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.Configuration.Attributes;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Services;
```
…and **replace `ImportAsync`** with this version (fixes the crash when a CSV contains the same book twice):
```csharp
    /// ImportAsync - uvozi redove u kolekciju, preskace duplikate i belezi ImportLog
    public async Task<ImportResult> ImportAsync(int userId, Stream csv, string fileName, bool onlyOwned)
    {
        var rows = ParseRows(csv);
        var imported = 0;
        var skipped = 0;
        var addedBookIds = new HashSet<int>();

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Title) || string.IsNullOrWhiteSpace(row.Author)
                || (onlyOwned && !IsOwned(row)))
            {
                skipped++;
                continue;
            }

            var book = await FindOrCreateBookAsync(row);
            if (addedBookIds.Contains(book.Id) ||
                await db.CollectionItems.AnyAsync(x => x.UserId == userId && x.BookId == book.Id))
            {
                skipped++;
                continue;
            }

            db.CollectionItems.Add(new CollectionItem
            {
                UserId = userId,
                BookId = book.Id,
                IsRead = row.ExclusiveShelf?.Trim() == "read",
                Notes = string.IsNullOrWhiteSpace(row.PrivateNotes) ? null : row.PrivateNotes
            });
            addedBookIds.Add(book.Id);
            imported++;
        }

        db.ImportLogs.Add(new ImportLog
        {
            UserId = userId, FileName = fileName, TotalRows = rows.Count,
            ImportedCount = imported, SkippedCount = skipped
        });
        await db.SaveChangesAsync();
        return new ImportResult(rows.Count, imported, skipped);
    }
```

## Step 9 – Program.cs (replace the whole "Hello World" file)

```csharp
using System.Text.Json.Serialization;
using BookBuddy.Data;
using BookBuddy.Models;
using BookBuddy.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Kontroleri; enum vrednosti se u JSON-u salju kao tekst ("Available", "Lent")
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<LoanService>();
builder.Services.AddScoped<GoodreadsImportService>();

// Autentifikacija kolacicem; API vraca 401/403 umesto preusmeravanja
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Primena migracija i pocetni podaci pri pokretanju
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    DbSeeder.Seed(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>());
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

## Step 10 – First migration and run

Create an empty `BookBuddy/Controllers/` folder and `BookBuddy/wwwroot/` folder first, then:

```powershell
cd BookBuddy
dotnet ef migrations add InitialCreate -o Data/Migrations
dotnet run --launch-profile http
cd ..
```

Check: `bookbuddy.db` appears in `BookBuddy/`. Open it in **DB Browser for SQLite** and confirm 2 users, 15 books, 8 collection items, 2 loans.
Changed a model later? Run `dotnet ef migrations add <Name> -o Data/Migrations`, or for a clean start delete `bookbuddy.db` and run again.

**Commit now** (e.g. `BB-0 Project skeleton, models, database`).

## Step 11 – Controllers (`BookBuddy/Controllers/`)

Every controller starts the same way:
```csharp
using System.Security.Claims;
using BookBuddy.Data;
using BookBuddy.Dtos;
using BookBuddy.Models;
using BookBuddy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Controllers;
```
and every user-owned one has
`private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);`
and **filters every query by it** (return 404 if the row belongs to someone else, NFR-05).

| # | File | What to write | Source |
|---|---|---|---|
| 11.1 | `AuthController.cs` | Register, Login, Logout, Me: copy from PDF 5.5 (change `using`s/namespace as above) **plus** the ChangePassword action below | PDF 5.5 |
| 11.2 | `LoansController.cs` | List, Lend, Return | PDF 6 (namespace only) |
| 11.3 | `ImportController.cs` | `[Authorize]`, `[Route("api/import")]`, inject `GoodreadsImportService importer`; `Goodreads` action from PDF 7.3; `History` action: `GET history` → user's `ImportLogs` ordered by `ImportedAt` desc | PDF 7.3 |
| 11.4 | `CollectionController.cs` | `GET ?status=&search=` (Include Book; filter by status + title/author contains), `GET {id}` (with loans + contact names), `POST` (bookId **or** title/author/isbn → find-or-create Book, then add item; 409 if already in collection), `PUT {id}`, `DELETE {id}` (409 if an active loan exists) | PDF 5.6 table |
| 11.5 | `ContactsController.cs` | `GET` (with active loan count), `GET {id}` (with loan history), `POST`/`PUT` with `ContactDto`, `DELETE` (409 "Kontakt ima aktivnu pozajmicu" if active loan) | PDF 5.6, 5.7, end of 6 |
| 11.6 | `BooksController.cs` | `GET ?search=` (anonymous), `PUT {id}` and `DELETE {id}` with `[Authorize(Roles = "Admin")]` | PDF 5.6 |
| 11.7 | `DashboardController.cs` | `GET` → total, available, lent, overdue, top borrower (contact with most loans), 5 latest loans | FR-11 |
| 11.8 | `AdminController.cs` | `[Authorize(Roles = "Admin")]`; `GET users`, `DELETE users/{id}` (cannot delete yourself) | FR-13 |

ChangePassword for `AuthController`:
```csharp
    /// ChangePassword - menja lozinku nakon provere stare lozinke
    [Authorize]
    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, dto.OldPassword) == PasswordVerificationResult.Failed)
            return BadRequest(new { message = "Stara lozinka nije ispravna." });
        if (dto.NewPassword.Length < 8 || !dto.NewPassword.Any(char.IsDigit))
            return BadRequest(new { message = "Lozinka mora imati bar 8 karaktera i jednu cifru." });

        user.PasswordHash = hasher.HashPassword(user, dto.NewPassword);
        await db.SaveChangesAsync();
        return NoContent();
    }
```

Test each endpoint as you go: add `BookBuddy/BookBuddy.http` (Visual Studio can send requests from it) or just test through the pages.

## Step 12 – Frontend (`BookBuddy/wwwroot/`)

JavaScript has no namespaces, so the PDF's code in section 8 works **unchanged**. Order:

1. `css/site.css`: PDF 8.4.
2. `js/api.js`: PDF 8.1.
3. `js/nav.js`: builds the navbar from `/api/auth/me`, shows the overdue badge (`/api/loans?filter=overdue` count), and shows the Admin link only for admins; adds the logout button and the dark-mode toggle.
4. `index.html`, `login.html`, `register.html` (+ `js/auth.js`).
5. `dashboard.html` (+ `js/dashboard.js`).
6. `collection.html` (+ `js/collection.js`). It must read `?status=` from the URL, and each card must be `.book-card` containing an `<a href="item.html?id=...">`.
7. `item.html` + `js/item.js`: PDF 8.2.
8. `contacts.html`, `loans.html` (reminder button from PDF 8.3), `import.html`, `admin.html`.

**IDs the Selenium tests need:**

| Page | Element ids / text |
|---|---|
| login.html | `email`, `password`, `loginBtn`; on success redirect to `dashboard.html` |
| dashboard.html | `<h1>Kontrolna tabla</h1>` (first h1 on the page) |
| collection.html | cards `.book-card a` |
| item.html | `lendForm`, `contactSelect`, `lendBtn`, `statusBadge`, `lendMessage` |
| import.html | `csvFile`, `onlyOwned`, `importBtn`, `importStatus` (text starts with "Uvezeno") |

## Step 13 – Sample Goodreads file

Create `docs/sample_goodreads.csv` (header line from PDF 7.1, 10–15 rows, some with `Owned Copies` = 1, include one row twice to show duplicate skipping). Import it once by hand to check it works.

## Step 14 – Unit tests (`BookBuddy.Tests/`)

**LoanServiceTests.cs**
```csharp
using BookBuddy.Data;
using BookBuddy.Models;
using BookBuddy.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Tests;

/// LoanServiceTests - testira poslovna pravila nad SQLite bazom u memoriji
public class LoanServiceTests : IDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly AppDbContext db;
    private readonly LoanService service;

    public LoanServiceTests()
    {
        connection.Open();
        db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        db.Users.Add(new User { Id = 1, Username = "ana", Email = "ana@test.rs" });
        db.Books.Add(new Book { Id = 1, Title = "1984", Author = "George Orwell" });
        db.CollectionItems.Add(new CollectionItem { Id = 1, UserId = 1, BookId = 1 });
        db.Contacts.Add(new Contact { Id = 1, UserId = 1, FirstName = "Marko", LastName = "Marković", Phone = "0641234567" });
        db.SaveChanges();
        service = new LoanService(db);
    }

    [Fact]
    public async Task Lend_AvailableBook_SetsStatusLent()
    {
        await service.LendAsync(1, 1, 1, DateTime.Today.AddDays(30), null);
        Assert.Equal(CopyStatus.Lent, db.CollectionItems.Single().Status);
        Assert.Single(db.Loans);
    }

    [Fact]
    public async Task Lend_AlreadyLentBook_Throws()
    {
        await service.LendAsync(1, 1, 1, null, null);
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.LendAsync(1, 1, 1, null, null));
    }

    [Fact]
    public async Task Lend_WithPastDueDate_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => service.LendAsync(1, 1, 1, DateTime.Today.AddDays(-1), null));
    }

    [Fact]
    public async Task Lend_OtherUsersBook_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => service.LendAsync(2, 1, 1, null, null));
    }

    [Fact]
    public async Task Return_ActiveLoan_MakesBookAvailable()
    {
        var loan = await service.LendAsync(1, 1, 1, null, null);
        await service.ReturnAsync(1, loan.Id);
        Assert.Equal(CopyStatus.Available, db.CollectionItems.Single().Status);
        Assert.NotNull(db.Loans.Single().ReturnedOn);
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }
}
```

**GoodreadsImportServiceTests.cs**
```csharp
using BookBuddy.Services;

namespace BookBuddy.Tests;

/// GoodreadsImportServiceTests - testira ciscenje ISBN-a i prepoznavanje posedovanih knjiga
public class GoodreadsImportServiceTests
{
    [Theory]
    [InlineData("=\"9780451526533\"", "9780451526533")]
    [InlineData("=\"\"", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void CleanIsbn_ReturnsDigitsOrNull(string? raw, string? expected)
    {
        Assert.Equal(expected, GoodreadsImportService.CleanIsbn(raw));
    }

    [Fact]
    public void IsOwned_OwnedCopiesOne_True() =>
        Assert.True(GoodreadsImportService.IsOwned(new GoodreadsRow { OwnedCopies = "1" }));

    [Fact]
    public void IsOwned_OwnedShelf_True() =>
        Assert.True(GoodreadsImportService.IsOwned(new GoodreadsRow { OwnedCopies = "0", Bookshelves = "owned, classics" }));

    [Fact]
    public void IsOwned_Neither_False() =>
        Assert.False(GoodreadsImportService.IsOwned(new GoodreadsRow { OwnedCopies = "0", Bookshelves = "to-read" }));
}
```

Run from the root: `dotnet test BookBuddy.Tests`

## Step 15 – Selenium tests (`BookBuddy.UiTests/BookBuddyUiTests.cs`)

Copy PDF section 9.2 with these changes:
- the namespace stays `BookBuddy.UiTests`;
- the CSV path goes up **4** folders, not 5:
```csharp
        var csvPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "..", "..", "..", "..", "docs", "sample_goodreads.csv"));
```

Run (two terminals, from the root):
```powershell
# terminal 1 - fresh data first
Remove-Item BookBuddy/bookbuddy.db -ErrorAction SilentlyContinue
dotnet run --project BookBuddy --launch-profile http

# terminal 2
dotnet test BookBuddy.UiTests
```

## Step 16 – Finish

Follow the PDF from here:
1. README.md (PDF 12).
2. Screenshots, including commented code (PDF 13 checklist).
3. `git tag v1.0-commented`, remove comments (PDF 11; regexes work the same), `git tag v1.1-submission`.
4. Assemble the Serbian document (PDF 12).

---

### Suggested split across sprints (matches PDF 10.1)

| Sprint | Steps |
|---|---|
| 0 | 1–10 (+ requirements and diagrams from the PDF) |
| 1 | 11.1, 11.4, 11.6, frontend 12.1–12.7 for login/collection/item |
| 2 | 11.2, 11.5, contacts + loans pages, Step 14 |
| 3 | 11.3, 11.7, 11.8, import/dashboard/admin pages, Steps 13, 15, 16 |
