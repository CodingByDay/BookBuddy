namespace BookBuddy.Services;

/// NotFoundException - trazeni zapis ne postoji ili ne pripada korisniku
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}

/// BusinessRuleException - akcija krsi poslovno pravilo (npr. knjiga je vec pozajmljena)
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message)
    {
    }
}
