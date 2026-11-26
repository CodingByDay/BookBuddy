using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace BookBuddy.UiTests;

/// BookBuddyUiTests - end-to-end testovi kroz pravi Chrome pregledac (aplikacija mora biti pokrenuta na portu 5080)
public class BookBuddyUiTests : IDisposable
{
    private readonly string BaseUrl = "http://localhost:5080";
    private readonly IWebDriver driver;
    private readonly WebDriverWait wait;

    public BookBuddyUiTests()
    {
        if (Environment.GetEnvironmentVariable("BOOKBUDDY_URL") != null)
        {
            BaseUrl = Environment.GetEnvironmentVariable("BOOKBUDDY_URL");
        }

        ChromeOptions options = new ChromeOptions();
        options.AddArgument("--window-size=1280,900");
        if (Environment.GetEnvironmentVariable("BOOKBUDDY_HEADLESS") == "1")
            options.AddArgument("--headless=new");
        driver = new ChromeDriver(options);
        wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
    }

    /// TextOf - ceka da se element pojavi na (novoj) strani i vraca njegov tekst
    private string TextOf(string id)
    {
        return wait.Until(d => d.FindElement(By.Id(id)).Text);
    }

    /// LogIn - pomocna metoda: otvara stranu za prijavu i prijavljuje korisnika
    private void LogIn(string email = "test@bookbuddy.rs", string password = "Test123!")
    {
        driver.Navigate().GoToUrl(BaseUrl + "/Account/Login");
        driver.FindElement(By.Id("email")).SendKeys(email);
        driver.FindElement(By.Id("password")).SendKeys(password);
        driver.FindElement(By.Id("loginBtn")).Click();
        wait.Until(d => d.FindElement(By.TagName("h1")).Text == "Kontrolna tabla");
    }

    /// TC1 - ispravni podaci vode na kontrolnu tablu
    [Fact]
    public void Login_WithValidCredentials_OpensDashboard()
    {
        LogIn();

        Assert.Equal("Kontrolna tabla", driver.FindElement(By.TagName("h1")).Text);
    }

    /// TC1b - pogresna lozinka prikazuje poruku o gresci
    [Fact]
    public void Login_WithWrongPassword_ShowsError()
    {
        driver.Navigate().GoToUrl(BaseUrl + "/Account/Login");
        driver.FindElement(By.Id("email")).SendKeys("test@bookbuddy.rs");
        driver.FindElement(By.Id("password")).SendKeys("pogresna1");
        driver.FindElement(By.Id("loginBtn")).Click();

        wait.Until(d => d.FindElement(By.Id("loginError")).Text.Length > 0);
        Assert.Contains("Pogrešan email ili lozinka.", TextOf("loginError"));
    }

    /// TC2 - pozajmljivanje dostupne knjige menja njen status u Pozajmljena
    [Fact]
    public void LendBook_ToContact_ChangesStatusToLent()
    {
        LogIn();
        driver.Navigate().GoToUrl(BaseUrl + "/Collection?status=Available");
        driver.FindElement(By.CssSelector("a.book-link")).Click();

        IWebElement contactSelect = wait.Until(d => d.FindElement(By.Id("contactSelect")));
        new SelectElement(contactSelect).SelectByText("Marko Marković");
        driver.FindElement(By.Id("lendBtn")).Click();

        wait.Until(d => d.FindElement(By.Id("statusBadge")).Text == "Pozajmljena");
        Assert.Equal("Knjiga je pozajmljena.", TextOf("successMessage"));
    }

    /// TC3 - vracanje knjige uklanja red iz aktivnih pozajmica na kontrolnoj tabli
    [Fact]
    public void ReturnBook_FromActiveLoans_RemovesRow()
    {
        LogIn();
        int before = driver.FindElements(By.CssSelector("#loansTable .return-btn")).Count;
        Assert.True(before > 0);

        driver.FindElement(By.CssSelector("#loansTable .return-btn")).Click();

        Assert.Equal("Knjiga je vraćena.", TextOf("successMessage"));
        Assert.Equal(before - 1, driver.FindElements(By.CssSelector("#loansTable .return-btn")).Count);
    }

    /// TC4 - kontakt bez telefona i email-a se ne cuva
    [Fact]
    public void AddContact_WithoutPhoneAndEmail_ShowsValidationError()
    {
        LogIn();
        driver.Navigate().GoToUrl(BaseUrl + "/Contacts");
        int before = driver.FindElements(By.CssSelector("#contactsTable tbody tr")).Count;

        driver.FindElement(By.Id("newContactBtn")).Click();
        wait.Until(d => d.FindElement(By.Id("firstName"))).SendKeys("Ana");
        driver.FindElement(By.Id("saveContactBtn")).Click();

        wait.Until(d => d.FindElement(By.Id("phoneError")).Text.Length > 0);
        Assert.Equal("Unesite telefon ili email.", TextOf("phoneError"));
        driver.Navigate().GoToUrl(BaseUrl + "/Contacts");
        Assert.Equal(before, driver.FindElements(By.CssSelector("#contactsTable tbody tr")).Count);
    }

    /// TC5 - rucno dodavanje nove knjige u kolekciju otvara njenu stranu sa statusom Dostupna
    [Fact]
    public void AddBook_Manually_OpensBookPageAsAvailable()
    {
        string title = "Test knjiga " + DateTime.Now.Ticks;
        LogIn();
        driver.Navigate().GoToUrl(BaseUrl + "/Collection");

        driver.FindElement(By.Id("addToggle")).Click();
        driver.FindElement(By.Id("Title")).SendKeys(title);
        driver.FindElement(By.Id("Author")).SendKeys("Test Autor");
        driver.FindElement(By.Id("Location")).SendKeys("Radna soba");
        driver.FindElement(By.Id("saveBookBtn")).Click();

        Assert.Equal("Knjiga je dodata u kolekciju.", TextOf("successMessage"));
        Assert.Equal(title, driver.FindElement(By.TagName("h1")).Text);
        Assert.Equal("Dostupna", driver.FindElement(By.Id("statusBadge")).Text);
    }

    public void Dispose()
    {
        driver.Quit();
    }
}
