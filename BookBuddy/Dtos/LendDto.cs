namespace BookBuddy.Dtos;

/// LendDto - podaci iz forme za pozajmljivanje primerka knjige kontaktu
public class LendDto
{
    public int CollectionItemId { get; set; }
    public int ContactId { get; set; }
    public DateTime? DueDate { get; set; }
    public string Note { get; set; }
}

/// ImportResult - izvestaj o uvozu (ukupno redova, uvezeno, preskoceno)
public class ImportResult
{
    public int Total { get; set; }
    public int Imported { get; set; }
    public int Skipped { get; set; }
}
