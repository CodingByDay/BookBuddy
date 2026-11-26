namespace BookBuddy.Models;

/// Labels - srpski nazivi i Bootstrap boje za enum vrednosti (koriste ih pogledi)
public static class Labels
{
    /// Status - naziv statusa primerka na srpskom
    public static string Status(CopyStatus status)
    {
        switch (status)
        {
            case CopyStatus.Available:
                return "Dostupna";
            case CopyStatus.Lent:
                return "Pozajmljena";
            default:
                return "Izgubljena";
        }
    }

    /// Condition - naziv stanja primerka na srpskom
    public static string Condition(BookCondition condition)
    {
        switch (condition)
        {
            case BookCondition.New:
                return "Nova";
            case BookCondition.Good:
                return "Dobra";
            case BookCondition.Worn:
                return "Pohabana";
            default:
                return "Oštećena";
        }
    }

    /// Date - datum u formatu dd.MM.yyyy, ili prazan tekst ako datum ne postoji
    public static string Date(DateTime? date)
    {
        if (date == null)
        {
            return "";
        }
        return date.Value.ToString("dd.MM.yyyy");
    }

    /// StatusBadge - Bootstrap klasa oznake za status primerka
    public static string StatusBadge(CopyStatus status)
    {
        switch (status)
        {
            case CopyStatus.Available:
                return "bg-success";
            case CopyStatus.Lent:
                return "bg-warning text-dark";
            default:
                return "bg-secondary";
        }
    }
}
