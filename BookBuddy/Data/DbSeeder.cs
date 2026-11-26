using BookBuddy.Models;
using Microsoft.AspNetCore.Identity;

namespace BookBuddy.Data;

/// DbSeeder - puni praznu bazu demo podacima (admin, test korisnik, knjige, kontakti, pozajmice)
public static class DbSeeder
{
    /// Seed - izvrsava se samo kada tabela Users nema nijedan red
    public static void Seed(AppDbContext db, IPasswordHasher<User> hasher)
    {
        if (db.Users.Any())
        {
            return;
        }

        User admin = new User();
        admin.Username = "admin";
        admin.Email = "admin@bookbuddy.rs";
        admin.Role = "Admin";
        admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");

        User test = new User();
        test.Username = "test";
        test.Email = "test@bookbuddy.rs";
        test.PasswordHash = hasher.HashPassword(test, "Test123!");

        db.Users.Add(admin);
        db.Users.Add(test);

        List<Book> books = new List<Book>();
        books.Add(NewBook("1984", "George Orwell", "9780451524935", 1949));
        books.Add(NewBook("Animal Farm", "George Orwell", "9780451526342", 1945));
        books.Add(NewBook("To Kill a Mockingbird", "Harper Lee", "9780061120084", 1960));
        books.Add(NewBook("The Great Gatsby", "F. Scott Fitzgerald", "9780743273565", 1925));
        books.Add(NewBook("Pride and Prejudice", "Jane Austen", "9780141439518", 1813));
        books.Add(NewBook("The Hobbit", "J.R.R. Tolkien", "9780547928227", 1937));
        books.Add(NewBook("The Catcher in the Rye", "J.D. Salinger", "9780316769488", 1951));
        books.Add(NewBook("Brave New World", "Aldous Huxley", "9780060850524", 1932));
        books.Add(NewBook("Fahrenheit 451", "Ray Bradbury", "9781451673319", 1953));
        books.Add(NewBook("The Alchemist", "Paulo Coelho", "9780062315007", 1988));
        books.Add(NewBook("Sapiens", "Yuval Noah Harari", "9780062316097", 2011));
        books.Add(NewBook("Dune", "Frank Herbert", "9780441172719", 1965));
        books.Add(NewBook("The Little Prince", "Antoine de Saint-Exupéry", "9780156012195", 1943));
        books.Add(NewBook("Crime and Punishment", "Fyodor Dostoevsky", "9780143058144", 1866));
        books.Add(NewBook("The Bridge on the Drina", "Ivo Andrić", "9780226020457", 1945));
        foreach (Book book in books)
        {
            db.Books.Add(book);
        }
        db.SaveChanges();

        List<CollectionItem> items = new List<CollectionItem>();
        for (int i = 0; i < 8; i++)
        {
            CollectionItem item = new CollectionItem();
            item.UserId = test.Id;
            item.BookId = books[i].Id;
            item.IsRead = i % 2 == 0;
            item.AddedAt = DateTime.UtcNow.AddDays(-60 + i);
            if (i < 4)
            {
                item.Location = "Dnevna soba, polica 1";
            }
            else
            {
                item.Location = "Spavaća soba, polica 2";
            }
            items.Add(item);
            db.CollectionItems.Add(item);
        }

        Contact marko = new Contact();
        marko.UserId = test.Id;
        marko.FirstName = "Marko";
        marko.LastName = "Marković";
        marko.Phone = "0641234567";
        marko.Email = "marko@example.com";
        marko.Note = "Kolega sa posla";

        Contact jelena = new Contact();
        jelena.UserId = test.Id;
        jelena.FirstName = "Jelena";
        jelena.LastName = "Jovanović";
        jelena.Email = "jelena@example.com";

        db.Contacts.Add(marko);
        db.Contacts.Add(jelena);
        db.SaveChanges();

        Loan activeLoan = new Loan();
        activeLoan.CollectionItemId = items[0].Id;
        activeLoan.ContactId = marko.Id;
        activeLoan.LentOn = DateTime.Today.AddDays(-10);
        activeLoan.DueDate = DateTime.Today.AddDays(20);
        items[0].Status = CopyStatus.Lent;

        Loan overdueLoan = new Loan();
        overdueLoan.CollectionItemId = items[1].Id;
        overdueLoan.ContactId = jelena.Id;
        overdueLoan.LentOn = DateTime.Today.AddDays(-45);
        overdueLoan.DueDate = DateTime.Today.AddDays(-15);
        overdueLoan.Note = "Obećala da vraća posle ispita";
        items[1].Status = CopyStatus.Lent;

        Loan returnedLoan = new Loan();
        returnedLoan.CollectionItemId = items[2].Id;
        returnedLoan.ContactId = marko.Id;
        returnedLoan.LentOn = DateTime.Today.AddDays(-90);
        returnedLoan.DueDate = DateTime.Today.AddDays(-60);
        returnedLoan.ReturnedOn = DateTime.Today.AddDays(-62);

        db.Loans.Add(activeLoan);
        db.Loans.Add(overdueLoan);
        db.Loans.Add(returnedLoan);
        db.SaveChanges();
    }

    /// NewBook - pravi knjigu sa Open Library naslovnicom po ISBN-u
    private static Book NewBook(string title, string author, string isbn, int year)
    {
        Book book = new Book();
        book.Title = title;
        book.Author = author;
        book.Isbn13 = isbn;
        book.PublishedYear = year;
        book.CoverUrl = "https://covers.openlibrary.org/b/isbn/" + isbn + "-M.jpg";
        return book;
    }
}
