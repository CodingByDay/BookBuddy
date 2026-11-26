using BookBuddy.Models;
using Microsoft.EntityFrameworkCore;

namespace BookBuddy.Data;

/// AppDbContext - EF Core kontekst; definise tabele, indekse i relacije
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Book> Books { get; set; }
    public DbSet<CollectionItem> CollectionItems { get; set; }
    public DbSet<Contact> Contacts { get; set; }
    public DbSet<Loan> Loans { get; set; }
    public DbSet<ImportLog> ImportLogs { get; set; }

    /// OnModelCreating - jedinstveni indeksi, enum vrednosti kao tekst i strani kljucevi ka korisniku
    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        builder.Entity<Book>().HasIndex(b => b.Isbn13).IsUnique();
        builder.Entity<CollectionItem>().HasIndex(i => new { i.UserId, i.BookId }).IsUnique();
        builder.Entity<CollectionItem>().Property(i => i.Status).HasConversion<string>();
        builder.Entity<CollectionItem>().Property(i => i.Condition).HasConversion<string>();
        builder.Entity<Contact>().HasOne<User>().WithMany().HasForeignKey(c => c.UserId);
        builder.Entity<ImportLog>().HasOne<User>().WithMany().HasForeignKey(l => l.UserId);
    }
}
