using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Static helper: loads/saves library.json and holds all business rules.
// Methods that can fail return an error message (null = success).
public static class DataManager
{
    static LibraryData data;

    public static readonly string[] DefaultCategories =
        { "Fiction", "Non-fiction", "Science", "History", "Technology", "Children", "Other" };

    static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, "library.json"); }
    }

    public static LibraryData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static AppSettings Settings { get { return Data.settings; } }

    // ---------------------------------------------------------------- load / save
    static void Load()
    {
        data = null;
        try
        {
            if (File.Exists(FilePath))
                data = JsonUtility.FromJson<LibraryData>(File.ReadAllText(FilePath));
        }
        catch (Exception e)
        {
            Debug.LogError("Load failed: " + e.Message);
            KeepCorruptCopy();
        }
        if (data == null) data = new LibraryData();
        Fix();
    }

    // keeps an unreadable file instead of overwriting it with an empty library
    static void KeepCorruptCopy()
    {
        try
        {
            if (File.Exists(FilePath))
                File.Copy(FilePath, FilePath + ".corrupt-" + DateTime.Now.Ticks, true);
        }
        catch (Exception) { }
    }

    // makes old save files (without the newer fields) valid
    static void Fix()
    {
        if (data.books == null) data.books = new List<Book>();
        if (data.members == null) data.members = new List<Member>();
        if (data.loans == null) data.loans = new List<Loan>();
        if (data.settings == null) data.settings = new AppSettings();
        if (data.settings.loanDays < 1) data.settings.loanDays = 14;
        if (data.settings.renewDays < 1) data.settings.renewDays = 7;
        if (data.settings.maxLoansPerMember < 1) data.settings.maxLoansPerMember = 5;

        foreach (Book b in data.books)
        {
            if (string.IsNullOrEmpty(b.category)) b.category = "Other";
            if (b.isbn == null) b.isbn = "";
            if (b.author == null) b.author = "";
            if (string.IsNullOrEmpty(b.addedDate)) b.addedDate = Loan.Today();
        }
        foreach (Member m in data.members)
        {
            if (m.phone == null) m.phone = "";
            if (m.email == null) m.email = "";
            if (string.IsNullOrEmpty(m.joinDate)) m.joinDate = Loan.Today();
        }
        foreach (Loan l in data.loans)
            if (l.returnDate == null) l.returnDate = "";
    }

    // writes to a temp file first, so a crash while saving cannot destroy the library
    public static void Save()
    {
        try
        {
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
        }
        catch (Exception e)
        {
            Debug.LogError("Save failed: " + e.Message);
        }
    }

    // ---------------------------------------------------------------- books
    public static Book GetBook(string id)
    {
        return Data.books.FirstOrDefault(b => b.id == id);
    }

    public static void AddBook(Book book)
    {
        Data.books.Add(book);
        Save();
    }

    public static string UpdateBook(string id, string title, string author, string category, string isbn, int copies)
    {
        Book b = GetBook(id);
        if (b == null) return "Book not found";
        int lent = b.OnLoan;
        if (copies < lent) return "Copies cannot be fewer than the " + lent + " lent out";
        b.title = title;
        b.author = author;
        b.category = string.IsNullOrEmpty(category) ? "Other" : category;
        b.isbn = isbn;
        b.totalCopies = copies;
        b.availableCopies = copies - lent;
        Save();
        return null;
    }

    public static string DeleteBook(string id)
    {
        if (Data.loans.Any(l => l.bookId == id && !l.IsReturned))
            return "This book is currently lent out";
        Data.books.RemoveAll(b => b.id == id);
        Save();
        return null;
    }

    public static int TimesBorrowed(string bookId)
    {
        return Data.loans.Count(l => l.bookId == bookId);
    }

    // default categories plus any custom ones that are already used
    public static List<string> Categories()
    {
        List<string> list = new List<string>(DefaultCategories);
        foreach (Book b in Data.books)
            if (!string.IsNullOrEmpty(b.category) && !list.Contains(b.category)) list.Add(b.category);
        return list;
    }

    // ---------------------------------------------------------------- members
    public static Member GetMember(string id)
    {
        return Data.members.FirstOrDefault(m => m.id == id);
    }

    public static void AddMember(Member member)
    {
        Data.members.Add(member);
        Save();
    }

    public static string UpdateMember(string id, string name, string phone, string email)
    {
        Member m = GetMember(id);
        if (m == null) return "Member not found";
        m.fullName = name;
        m.phone = phone;
        m.email = email;
        Save();
        return null;
    }

    public static string DeleteMember(string id)
    {
        if (Data.loans.Any(l => l.memberId == id && !l.IsReturned))
            return "This member has unreturned books";
        Data.members.RemoveAll(m => m.id == id);
        Save();
        return null;
    }

    // ---------------------------------------------------------------- loans
    public static string Lend(string bookId, string memberId, int days)
    {
        Book book = GetBook(bookId);
        Member member = GetMember(memberId);
        if (book == null || member == null) return "Book or member not found";
        if (book.availableCopies < 1) return "No copies available";
        if (Data.loans.Any(l => !l.IsReturned && l.bookId == bookId && l.memberId == memberId))
            return member.fullName + " already has this book";
        if (ActiveLoansOfMember(memberId).Count >= Settings.maxLoansPerMember)
            return "Loan limit reached (" + Settings.maxLoansPerMember + " books)";

        Data.loans.Add(new Loan(bookId, memberId, days));
        book.availableCopies--;
        Save();
        return null;
    }

    public static string Return(string loanId)
    {
        Loan loan = Data.loans.FirstOrDefault(l => l.id == loanId);
        if (loan == null) return "Loan not found";
        if (loan.IsReturned) return "Already returned";

        loan.returnDate = Loan.Today();
        Book book = GetBook(loan.bookId);
        if (book != null && book.availableCopies < book.totalCopies)
            book.availableCopies++;
        Save();
        return null;
    }

    public static bool CanRenew(Loan loan)
    {
        return loan != null && !loan.IsReturned && !loan.IsOverdue && loan.renewals < Settings.maxRenewals;
    }

    public static string Renew(string loanId)
    {
        Loan loan = Data.loans.FirstOrDefault(l => l.id == loanId);
        if (loan == null) return "Loan not found";
        if (loan.IsReturned) return "Already returned";
        if (loan.IsOverdue) return "Overdue loans cannot be renewed";
        if (loan.renewals >= Settings.maxRenewals) return "Renewal limit reached";

        loan.dueDate = Loan.Format(Loan.Parse(loan.dueDate).AddDays(Settings.renewDays));
        loan.renewals++;
        Save();
        return null;
    }

    public static float FineFor(Loan loan)
    {
        return loan.DaysOverdue() * Settings.finePerDay;
    }

    // ---------------------------------------------------------------- queries
    public static List<Loan> ActiveLoans()
    {
        return Data.loans.Where(l => !l.IsReturned).ToList();
    }

    public static List<Loan> ActiveLoansOfMember(string memberId)
    {
        return Data.loans.Where(l => !l.IsReturned && l.memberId == memberId).ToList();
    }

    // newest first
    public static List<Loan> LoansOfBook(string bookId)
    {
        List<Loan> list = Data.loans.Where(l => l.bookId == bookId).ToList();
        list.Reverse();
        return list;
    }

    public static List<Loan> LoansOfMember(string memberId)
    {
        List<Loan> list = Data.loans.Where(l => l.memberId == memberId).ToList();
        list.Reverse();
        return list;
    }

    public static int OverdueCount()
    {
        return Data.loans.Count(l => l.IsOverdue);
    }

    public static int TotalCopies() { return Data.books.Sum(b => b.totalCopies); }
    public static int AvailableCopies() { return Data.books.Sum(b => b.availableCopies); }

    // fines that are still running (overdue books not yet returned)
    public static float OutstandingFines()
    {
        float sum = 0f;
        foreach (Loan l in Data.loans)
            if (l.IsOverdue) sum += FineFor(l);
        return sum;
    }

    public static float OutstandingFines(string memberId)
    {
        float sum = 0f;
        foreach (Loan l in Data.loans)
            if (l.memberId == memberId && l.IsOverdue) sum += FineFor(l);
        return sum;
    }

    // ---------------------------------------------------------------- backup
    public static string ExportJson()
    {
        return JsonUtility.ToJson(Data, true);
    }

    public static string SaveBackupFile()
    {
        string dir = Path.Combine(Application.persistentDataPath, "backups");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "library-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
        File.WriteAllText(path, ExportJson());
        return path;
    }

    public static string ImportJson(string json)
    {
        if (string.IsNullOrEmpty(json) || !json.TrimStart().StartsWith("{"))
            return "The clipboard does not contain a backup";
        LibraryData imported;
        try { imported = JsonUtility.FromJson<LibraryData>(json); }
        catch (Exception) { return "The backup is damaged"; }
        if (imported == null || imported.books == null || imported.members == null || imported.loans == null)
            return "The backup is damaged";

        bool dark = Settings.darkMode;
        data = imported;
        Fix();
        data.settings.darkMode = dark;
        Save();
        return null;
    }

    public static void ClearAll()
    {
        AppSettings keep = Settings;
        data = new LibraryData();
        data.settings = keep;
        Save();
    }

    // ---------------------------------------------------------------- sample data
    public static void AddSampleData()
    {
        string[,] books =
        {
            { "The Great Gatsby", "F. Scott Fitzgerald", "Fiction", "3" },
            { "1984", "George Orwell", "Fiction", "4" },
            { "Pride and Prejudice", "Jane Austen", "Fiction", "2" },
            { "A Brief History of Time", "Stephen Hawking", "Science", "2" },
            { "Cosmos", "Carl Sagan", "Science", "3" },
            { "Sapiens", "Yuval Noah Harari", "History", "3" },
            { "The Silk Roads", "Peter Frankopan", "History", "1" },
            { "Clean Code", "Robert C. Martin", "Technology", "2" },
            { "The Pragmatic Programmer", "Andrew Hunt", "Technology", "2" },
            { "Atomic Habits", "James Clear", "Non-fiction", "4" },
            { "The Little Prince", "Antoine de Saint-Exupery", "Children", "5" },
            { "Matilda", "Roald Dahl", "Children", "3" }
        };
        for (int i = 0; i < books.GetLength(0); i++)
            Data.books.Add(new Book(books[i, 0], books[i, 1], int.Parse(books[i, 3]), books[i, 2]));

        string[,] people =
        {
            { "Sara Ahmadi", "09120000001", "sara@example.com" },
            { "Ali Rezaei", "09120000002", "ali@example.com" },
            { "Maryam Karimi", "09120000003", "" },
            { "Reza Moradi", "09120000004", "reza@example.com" },
            { "Nina Hosseini", "09120000005", "" }
        };
        List<Member> added = new List<Member>();
        for (int i = 0; i < people.GetLength(0); i++)
        {
            Member m = new Member(people[i, 0], people[i, 1], people[i, 2]);
            Data.members.Add(m);
            added.Add(m);
        }

        // a few loans: one overdue, one due soon, one returned
        MakeSampleLoan(Data.books[Data.books.Count - 12 + 1], added[0], -20, 14, false);
        MakeSampleLoan(Data.books[Data.books.Count - 12 + 5], added[1], -12, 14, false);
        MakeSampleLoan(Data.books[Data.books.Count - 12 + 7], added[2], -3, 14, false);
        MakeSampleLoan(Data.books[Data.books.Count - 12 + 9], added[3], -30, 14, true);
        Save();
    }

    static void MakeSampleLoan(Book book, Member member, int startOffsetDays, int days, bool returned)
    {
        Loan l = new Loan(book.id, member.id, days);
        DateTime start = DateTime.Now.Date.AddDays(startOffsetDays);
        l.loanDate = Loan.Format(start);
        l.dueDate = Loan.Format(start.AddDays(days));
        if (returned) l.returnDate = Loan.Format(start.AddDays(days - 2));
        else book.availableCopies--;
        Data.loans.Add(l);
    }
}
