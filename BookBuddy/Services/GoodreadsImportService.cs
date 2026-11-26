using System.Globalization;
using BookBuddy.Data;
using BookBuddy.Dtos;
using BookBuddy.Models;
using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.Configuration.Attributes;

namespace BookBuddy.Services;

/// GoodreadsRow - jedan red iz Goodreads CSV izvoza (samo kolone koje koristimo)
public class GoodreadsRow
{
    [Name("Book Id")]
    public string BookId { get; set; }

    [Name("Title")]
    public string Title { get; set; }

    [Name("Author")]
    public string Author { get; set; }

    [Name("ISBN13")]
    public string Isbn13 { get; set; }

    [Name("Publisher")]
    public string Publisher { get; set; }

    [Name("Number of Pages")]
    public string Pages { get; set; }

    [Name("Year Published")]
    public string Year { get; set; }

    [Name("Exclusive Shelf")]
    public string ExclusiveShelf { get; set; }

    [Name("Bookshelves")]
    public string Bookshelves { get; set; }

    [Name("Private Notes")]
    public string PrivateNotes { get; set; }

    [Name("Owned Copies")]
    public string OwnedCopies { get; set; }
}

/// GoodreadsImportService - parsira Goodreads CSV i dodaje knjige u kolekciju korisnika
public class GoodreadsImportService
{
    private readonly AppDbContext db;

    public GoodreadsImportService(AppDbContext db)
    {
        this.db = db;
    }

    /// ParseRows - cita CSV u listu redova; nepoznate i nedostajuce kolone se ignorisu
    public static List<GoodreadsRow> ParseRows(Stream csv)
    {
        CsvConfiguration config = new CsvConfiguration(CultureInfo.InvariantCulture);
        config.HeaderValidated = null;
        config.MissingFieldFound = null;
        config.BadDataFound = null;

        using (StreamReader reader = new StreamReader(csv))
        using (CsvReader csvReader = new CsvReader(reader, config))
        {
            return csvReader.GetRecords<GoodreadsRow>().ToList();
        }
    }

    /// CleanIsbn - uklanja Goodreads formatiranje (="...") i vraca ISBN od 13 cifara ili null
    public static string CleanIsbn(string raw)
    {
        if (raw == null)
        {
            return null;
        }

        string digits = "";
        foreach (char c in raw)
        {
            if (char.IsDigit(c))
            {
                digits += c;
            }
        }

        if (digits.Length == 13)
        {
            return digits;
        }
        return null;
    }

    /// IsOwned - da li je korisnik na Goodreads-u oznacio da poseduje knjigu
    public static bool IsOwned(GoodreadsRow row)
    {
        int copies;
        if (int.TryParse(row.OwnedCopies, out copies) && copies > 0)
        {
            return true;
        }

        if (row.Bookshelves == null)
        {
            return false;
        }

        string[] shelves = row.Bookshelves.Split(',');
        foreach (string shelf in shelves)
        {
            if (shelf.Trim().ToLower() == "owned")
            {
                return true;
            }
        }
        return false;
    }

    /// Import - uvozi redove u kolekciju, preskace duplikate i belezi ImportLog
    public ImportResult Import(int userId, Stream csv, string fileName, bool onlyOwned)
    {
        List<GoodreadsRow> rows = ParseRows(csv);
        List<int> addedBookIds = new List<int>();
        int imported = 0;
        int skipped = 0;

        foreach (GoodreadsRow row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Title) || string.IsNullOrWhiteSpace(row.Author))
            {
                skipped++;
                continue;
            }
            if (onlyOwned && !IsOwned(row))
            {
                skipped++;
                continue;
            }

            Book book = FindOrCreateBook(row);
            bool alreadyOwned = db.CollectionItems.Any(i => i.UserId == userId && i.BookId == book.Id);
            if (alreadyOwned || addedBookIds.Contains(book.Id))
            {
                skipped++;
                continue;
            }

            CollectionItem item = new CollectionItem();
            item.UserId = userId;
            item.BookId = book.Id;
            item.IsRead = row.ExclusiveShelf == "read";
            if (!string.IsNullOrWhiteSpace(row.PrivateNotes))
            {
                item.Notes = row.PrivateNotes;
            }
            db.CollectionItems.Add(item);

            addedBookIds.Add(book.Id);
            imported++;
        }

        ImportLog log = new ImportLog();
        log.UserId = userId;
        log.FileName = fileName;
        log.TotalRows = rows.Count;
        log.ImportedCount = imported;
        log.SkippedCount = skipped;
        db.ImportLogs.Add(log);
        db.SaveChanges();

        ImportResult result = new ImportResult();
        result.Total = rows.Count;
        result.Imported = imported;
        result.Skipped = skipped;
        return result;
    }

    /// FindOrCreateBook - trazi knjigu u katalogu po ISBN-u (ili naslovu i autoru), a ako je nema kreira je
    private Book FindOrCreateBook(GoodreadsRow row)
    {
        string isbn = CleanIsbn(row.Isbn13);
        string title = row.Title.Trim();
        string author = row.Author.Trim();

        Book book;
        if (isbn != null)
        {
            book = db.Books.FirstOrDefault(b => b.Isbn13 == isbn);
        }
        else
        {
            book = db.Books.FirstOrDefault(b => b.Title == title && b.Author == author);
        }

        if (book != null)
        {
            return book;
        }

        book = new Book();
        book.Title = title;
        book.Author = author;
        book.Isbn13 = isbn;
        book.Publisher = row.Publisher;
        book.GoodreadsId = row.BookId;

        int pages;
        if (int.TryParse(row.Pages, out pages))
        {
            book.Pages = pages;
        }

        int year;
        if (int.TryParse(row.Year, out year))
        {
            book.PublishedYear = year;
        }

        db.Books.Add(book);
        db.SaveChanges();
        return book;
    }
}
