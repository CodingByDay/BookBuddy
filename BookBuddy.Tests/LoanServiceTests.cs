using BookBuddy.Data;
using BookBuddy.Models;
using BookBuddy.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Tests;

/// LoanServiceTests - testira poslovna pravila pozajmljivanja nad SQLite bazom u memoriji
public class LoanServiceTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly AppDbContext db;
    private readonly LoanService service;

    public LoanServiceTests()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        db = new AppDbContext(options);
        db.Database.EnsureCreated();

        db.Users.Add(new User { Id = 1, Username = "ana", Email = "ana@test.rs" });
        db.Users.Add(new User { Id = 2, Username = "petar", Email = "petar@test.rs" });
        db.Books.Add(new Book { Id = 1, Title = "1984", Author = "George Orwell" });
        db.CollectionItems.Add(new CollectionItem { Id = 1, UserId = 1, BookId = 1 });
        db.Contacts.Add(new Contact { Id = 1, UserId = 1, FirstName = "Marko", LastName = "Marković", Phone = "0641234567" });
        db.Contacts.Add(new Contact { Id = 2, UserId = 2, FirstName = "Jovan", LastName = "Jović", Phone = "0651234567" });
        db.SaveChanges();

        service = new LoanService(db);
    }

    [Fact]
    public void Lend_AvailableBook_SetsStatusLent()
    {
        service.Lend(1, 1, 1, DateTime.Today.AddDays(30), null);

        Assert.Equal(CopyStatus.Lent, db.CollectionItems.Find(1).Status);
        Assert.Equal(1, db.Loans.Count());
    }

    [Fact]
    public void Lend_AlreadyLentBook_Throws()
    {
        service.Lend(1, 1, 1, null, null);

        Assert.Throws<BusinessRuleException>(() => service.Lend(1, 1, 1, null, null));
    }

    [Fact]
    public void Lend_LostBook_Throws()
    {
        db.CollectionItems.Find(1).Status = CopyStatus.Lost;
        db.SaveChanges();

        Assert.Throws<BusinessRuleException>(() => service.Lend(1, 1, 1, null, null));
    }

    [Fact]
    public void Lend_WithPastDueDate_Throws()
    {
        Assert.Throws<BusinessRuleException>(() => service.Lend(1, 1, 1, DateTime.Today.AddDays(-1), null));
    }

    [Fact]
    public void Lend_OtherUsersBook_ThrowsNotFound()
    {
        Assert.Throws<NotFoundException>(() => service.Lend(2, 1, 2, null, null));
    }

    [Fact]
    public void Lend_ToOtherUsersContact_ThrowsNotFound()
    {
        Assert.Throws<NotFoundException>(() => service.Lend(1, 1, 2, null, null));
        Assert.Equal(CopyStatus.Available, db.CollectionItems.Find(1).Status);
    }

    [Fact]
    public void Return_ActiveLoan_MakesBookAvailable()
    {
        Loan loan = service.Lend(1, 1, 1, null, null);

        service.Return(1, loan.Id);

        Assert.Equal(CopyStatus.Available, db.CollectionItems.Find(1).Status);
        Assert.NotNull(db.Loans.Find(loan.Id).ReturnedOn);
    }

    [Fact]
    public void Return_AlreadyReturnedLoan_Throws()
    {
        Loan loan = service.Lend(1, 1, 1, null, null);
        service.Return(1, loan.Id);

        Assert.Throws<BusinessRuleException>(() => service.Return(1, loan.Id));
    }

    [Fact]
    public void Loan_PastDueDateAndNotReturned_IsOverdue()
    {
        Loan loan = new Loan();
        loan.LentOn = DateTime.Today.AddDays(-20);
        loan.DueDate = DateTime.Today.AddDays(-1);

        Assert.True(loan.IsActive());
        Assert.True(loan.IsOverdue());
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }
}
