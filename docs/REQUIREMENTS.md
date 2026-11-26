# BookBuddy – requirements, implementation map and test cases

This document replaces the Goodreads-related parts of `BookBuddy_Project_Guide.pdf`. The Goodreads CSV import was removed from scope; everything else follows the guide.

## 1. User categories

| Role | Rights |
|---|---|
| Guest | View the home page and the public book catalog, register, log in |
| User | Manage own collection and contacts, lend and return books, see the dashboard and loan history, change password, log out. Sees only their own data |
| Administrator | Everything a user can do, plus edit and delete books in the shared catalog and delete user accounts |

Contacts (the people who borrow books) are **not** users of the app. They are records in a user's address book.

## 2. Functional requirements

| ID | Requirement | Where it is implemented |
|---|---|---|
| FR-01 | A guest can register with username, email and password (min. 8 characters, at least one digit) | `AccountController.Register`, `Views/Account/Register` |
| FR-02 | A registered user can log in with email and password and log out | `AccountController.Login`, `Logout` |
| FR-03 | A logged-in user can change their password by entering the old and the new one | `AccountController.ChangePassword` |
| FR-04 | A user can add a book to their collection from the catalog or by entering title, author and optional ISBN; they can set location, condition, read flag and notes | `CollectionController.Add`, `Edit` |
| FR-05 | A user can search their collection by title/author and filter by status (Available, Lent, Lost) | `CollectionController.Index` |
| FR-06 | A user can add, edit and delete contacts (first name, last name, phone and/or email, note); at least one way of contact is required | `ContactsController`, `ContactDto.Validate` |
| FR-07 | A user can lend an available book to a contact with an optional due date and note; the book becomes Lent | `CollectionController.Lend`, `LoanService.Lend` |
| FR-08 | A user can mark a loan as returned; the book becomes Available again | `CollectionController.Return`, `LoanService.Return` |
| FR-09 | A user can see active loans, overdue loans (shown first, in red) and the full loan history per book and per contact | `HomeController.Index`, `Collection/Details`, `Contacts/Form` |
| FR-10 | A user can see a dashboard: total, available and lent books, overdue loans and the contact who borrows most | `HomeController.Index` |
| FR-11 | An administrator can edit and delete books in the shared catalog | `AdminController.EditBook`, `DeleteBook` |
| FR-12 | An administrator can list users and delete a user account (with all their data) | `AdminController.Index`, `DeleteUser` |

**Extras ("and then some"):**
- **Reminder button:** a "Podseti" button opens a pre-filled email to the borrower.
- **Lost books:** a book can be marked as lost, and lost books can't be lent.
- **Dashboard:** shows the top borrower.
- **Demo data:** loaded on first start, including an overdue loan, so the red highlight is visible immediately.

## 3. Non-functional requirements

| ID | Category | Requirement | How it is met |
|---|---|---|---|
| NFR-01 | System | Server: .NET 10 runtime on Windows/Linux/macOS. Client: a current Chrome, Edge or Firefox | ASP.NET Core, Bootstrap 5 |
| NFR-02 | Security | Passwords are stored only as salted PBKDF2 hashes | `PasswordHasher<User>` |
| NFR-03 | Security | The session uses an HttpOnly cookie; admin pages require the Admin role on the server; forms are protected against CSRF | Cookie auth, `[Authorize(Roles = "Admin")]`, anti-forgery filter in `Program.cs` |
| NFR-04 | Privacy | Contacts hold third-party personal data; only the user who created a contact can see it, and deleting a contact or user removes that data | Every query filters by the logged-in user's id; cascade delete |
| NFR-05 | Privacy | Opening another user's book or contact returns "not found" | `FirstOrDefault(... && i.UserId == userId)` in every action |
| NFR-06 | Data integrity | A book can have at most one active loan; a lent book or a contact with an active loan can't be deleted; the loan and the status change are saved together | `LoanService`, a single `SaveChanges` call (one transaction) |
| NFR-07 | Usability | Responsive layout; clear error messages in Serbian; every form is validated on the server | Bootstrap grid, DTO validation attributes, TempData messages |
| NFR-08 | Maintainability | Layered structure (Controllers / Services / Data); descriptive names; the submitted code has no comments | Project structure; comments are removed before submission |

## 4. Use cases (SK table)

| Case | Description | Actor | Precondition | Result |
|---|---|---|---|---|
| SK1 | Registracija | Gost | All fields filled in, email not taken, valid password | Account created, the user can log in |
| SK2 | Logovanje | Korisnik | Existing user, correct credentials | The user sees the dashboard |
| SK3 | Dodavanje knjige u kolekciju | Korisnik | Logged in, book chosen from the catalog or title and author entered | The book is in the collection with status Available |
| SK4 | Dodavanje kontakta | Korisnik | Name entered, plus a phone or an email in the correct format | The contact is saved and can be chosen when lending |
| SK5 | Pozajmljivanje knjige | Korisnik | The book is Available, the contact exists, the due date is not in the past | The loan is recorded, the book's status is Lent |
| SK6 | Vraćanje knjige | Korisnik | An active loan exists | The return date is recorded, the book is Available again |
| SK7 | Upravljanje katalogom | Administrator | Logged in with the Admin role | Book data is changed or deleted |

## 5. Test cases

| Test | Steps | Expected result | Automated in |
|---|---|---|---|
| TC1: Login with valid credentials | Open `/Account/Login`, enter `test@bookbuddy.rs` / `Test123!`, click "Prijavi se" | Dashboard opens with the heading "Kontrolna tabla" | `Login_WithValidCredentials_OpensDashboard` |
| TC1b: Login with wrong password | Same, with a wrong password | "Pogrešan email ili lozinka." | `Login_WithWrongPassword_ShowsError` |
| TC2: Lend a book | Log in, open the collection filtered to available books, open the first book, choose "Marko Marković", click "Pozajmi" | "Knjiga je pozajmljena.", badge shows "Pozajmljena" | `LendBook_ToContact_ChangesStatusToLent` |
| TC3: Return a book | Log in, click "Vraćeno" on the first active loan on the dashboard | "Knjiga je vraćena.", the row disappears | `ReturnBook_FromActiveLoans_RemovesRow` |
| TC4: Contact validation | Log in, open "Novi kontakt", enter only "Ana", click "Sačuvaj" | "Unesite telefon ili email.", no contact is created | `AddContact_WithoutPhoneAndEmail_ShowsValidationError` |
| TC5: Add a book by hand | Log in, open the collection, expand "Dodaj knjigu", enter title, author and location, click "Sačuvaj" | "Knjiga je dodata u kolekciju.", the book page opens with status "Dostupna" | `AddBook_Manually_OpensBookPageAsAvailable` |

Unit tests (`BookBuddy.Tests`) cover:
- **Lending rules:** lending an available book, lending an already lent or lost book, a due date in the past, another user's book or contact, returning a book and returning it twice, overdue detection.
- **Contact validation:** name required, phone or email required, phone and email format.

## 6. Sprint plan

| Sprint | Goal | Stories |
|---|---|---|
| Sprint 1 | Requirements and design are ready; the project skeleton runs | Requirements, use case / class / activity / ER diagrams, Jira backlog, solution, models, database and seed data |
| Sprint 2 | Users can log in, manage their collection and lend books | Registration and login, change password, collection, contacts, lending and returning, unit tests |
| Sprint 3 | Dashboard, admin and quality | Dashboard, admin panel, reminder button, Selenium tests, screenshots, final document, comment removal |
