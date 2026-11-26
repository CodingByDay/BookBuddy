# BookBuddy

BookBuddy is a web app for people who own physical books. It tracks your collection (where each book is, its condition, whether you have read it), the people you lend books to, and every loan: who has which book, since when and until when. Overdue loans are highlighted, and an existing library can be imported from a Goodreads CSV export.

Pre-exam project for Software Engineering, 2025/26.

## Tech stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core MVC, .NET 10 (C#) |
| Database | SQLite via Entity Framework Core 10.0.15 |
| Frontend | Razor views (.cshtml) + Bootstrap 5.3 |
| Auth | Cookie authentication + `PasswordHasher<User>` (PBKDF2) |
| CSV import | CsvHelper 33.1.0 |
| Tests | xUnit (unit), Selenium WebDriver 4.54 for C# (UI) |

## Running the app

Requires the .NET 10 SDK.

```powershell
dotnet run --project BookBuddy --launch-profile http
```

Or open `BookBuddy.slnx` in Visual Studio, choose the **http** profile, and press F5.

The app runs at **http://localhost:5080**. The database (`BookBuddy/bookbuddy.db`) is created on first start and filled with demo data. To reset the data, stop the app, delete `bookbuddy.db`, and start it again.

### Demo accounts

| Role | Email | Password |
|---|---|---|
| User | `test@bookbuddy.rs` | `Test123!` |
| Administrator | `admin@bookbuddy.rs` | `Admin123!` |

The test user starts with 8 books, 2 contacts, one active loan and one overdue loan.

## Importing from Goodreads

1. On goodreads.com open **My Books**, then **Import and export**, then **Export Library**.
2. Download `goodreads_library_export.csv`.
3. In BookBuddy, open **Kolekcija** (Collection), expand **Uvoz sa Goodreads-a** (Import from Goodreads), choose the file, and click **Uvezi** (Import).

A sample file is in `docs/sample_goodreads.csv`.

## Tests

```powershell
# unit tests (lending rules, Goodreads parser and import)
dotnet test BookBuddy.Tests

# UI tests: the app must already be running on port 5080 (in a second terminal)
dotnet test BookBuddy.UiTests
```

To run the UI tests without opening a browser window, set `$env:BOOKBUDDY_HEADLESS = "1"` first.
The UI tests change data (they lend and return books). Reset the database before a demo.

## Project structure

```
BookBuddy/            web app
  Models/             entities: User, Book, CollectionItem, Contact, Loan, ImportLog
  Data/               AppDbContext, DbSeeder, Migrations
  Dtos/               form models with validation
  Services/           LoanService, GoodreadsImportService
  Controllers/        MVC controllers (Home, Account, Collection, Contacts, Admin)
  Views/              Razor pages (.cshtml), one folder per controller
  wwwroot/            css/site.css
BookBuddy.Tests/      xUnit unit tests
BookBuddy.UiTests/    Selenium UI tests
docs/                 project guide, sample CSV, diagrams
```

## Team

| Member | Index number | Role |
|---|---|---|
| _name surname_ | _MIT xx/25_ | Product Owner |
| _name surname_ | _MIT xx/25_ | Scrum Master |
| _name surname_ | _MIT xx/25_ | Developer |
