using System.Text;
using BookBuddy.Data;
using BookBuddy.Dtos;
using BookBuddy.Models;
using BookBuddy.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Tests;

/// GoodreadsImportServiceTests - testira ciscenje ISBN-a, prepoznavanje posedovanih knjiga i sam uvoz
public class GoodreadsImportServiceTests : IDisposable
{
    private const string Header = "Book Id,Title,Author,ISBN13,Bookshelves,Exclusive Shelf,Private Notes,Owned Copies";
    private readonly SqliteConnection connection;
    private readonly AppDbContext db;
    private readonly GoodreadsImportService service;

    public GoodreadsImportServiceTests()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        db = new AppDbContext(options);
        db.Database.EnsureCreated();
        db.Users.Add(new User { Id = 1, Username = "ana", Email = "ana@test.rs" });
        db.SaveChanges();
        service = new GoodreadsImportService(db);
    }

    [Theory]
    [InlineData("=\"9780451526533\"", "9780451526533")]
    [InlineData("9780451526533", "9780451526533")]
    [InlineData("=\"\"", null)]
    [InlineData("0451526538", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void CleanIsbn_ReturnsThirteenDigitsOrNull(string raw, string expected)
    {
        Assert.Equal(expected, GoodreadsImportService.CleanIsbn(raw));
    }

    [Fact]
    public void IsOwned_OwnedCopiesOne_True()
    {
        GoodreadsRow row = new GoodreadsRow { OwnedCopies = "1" };
        Assert.True(GoodreadsImportService.IsOwned(row));
    }

    [Fact]
    public void IsOwned_OwnedShelf_True()
    {
        GoodreadsRow row = new GoodreadsRow { OwnedCopies = "0", Bookshelves = "owned, classics" };
        Assert.True(GoodreadsImportService.IsOwned(row));
    }

    [Fact]
    public void IsOwned_Neither_False()
    {
        GoodreadsRow row = new GoodreadsRow { OwnedCopies = "0", Bookshelves = "to-read" };
        Assert.False(GoodreadsImportService.IsOwned(row));
    }

    [Fact]
    public void ParseRows_GoodreadsIsbnFormat_IsCleaned()
    {
        List<GoodreadsRow> rows = GoodreadsImportService.ParseRows(Csv("1,\"Dune\",\"Frank Herbert\",=\"9780441172719\",\"\",read,\"\",1"));

        Assert.Single(rows);
        Assert.Equal("9780441172719", GoodreadsImportService.CleanIsbn(rows[0].Isbn13));
    }

    [Fact]
    public void Import_OnlyOwned_SkipsNotOwnedAndDuplicates()
    {
        MemoryStream csv = Csv(
            "1,\"Dune\",\"Frank Herbert\",=\"9780441172719\",\"\",read,\"Poklon\",1",
            "2,\"Educated\",\"Tara Westover\",=\"9780399590504\",\"\",to-read,\"\",0",
            "1,\"Dune\",\"Frank Herbert\",=\"9780441172719\",\"\",read,\"\",1",
            "3,\"Prokleta avlija\",\"Ivo Andrić\",=\"\",\"owned\",read,\"\",0");

        ImportResult result = service.Import(1, csv, "test.csv", true);

        Assert.Equal(4, result.Total);
        Assert.Equal(2, result.Imported);
        Assert.Equal(2, result.Skipped);

        CollectionItem dune = db.CollectionItems.Include(i => i.Book).First(i => i.Book.Title == "Dune");
        Assert.True(dune.IsRead);
        Assert.Equal("Poklon", dune.Notes);
        Assert.Equal(1, db.ImportLogs.Count());
    }

    [Fact]
    public void Import_SameFileTwice_ImportsNothingSecondTime()
    {
        string row = "1,\"Dune\",\"Frank Herbert\",=\"9780441172719\",\"\",read,\"\",1";
        service.Import(1, Csv(row), "a.csv", false);

        ImportResult second = service.Import(1, Csv(row), "a.csv", false);

        Assert.Equal(0, second.Imported);
        Assert.Equal(1, second.Skipped);
        Assert.Equal(1, db.Books.Count());
    }

    /// Csv - pravi CSV tok sa zaglavljem i zadatim redovima
    private static MemoryStream Csv(params string[] rows)
    {
        string text = Header + "\n" + string.Join("\n", rows);
        return new MemoryStream(Encoding.UTF8.GetBytes(text));
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }
}
