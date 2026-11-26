namespace BookBuddy.Models;

/// CopyStatus - stanje primerka knjige u kolekciji
public enum CopyStatus
{
    Available,
    Lent,
    Lost
}

/// BookCondition - fizicko stanje primerka knjige
public enum BookCondition
{
    New,
    Good,
    Worn,
    Damaged
}
