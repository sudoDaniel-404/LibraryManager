using System;
using System.Globalization;

[Serializable]
public class Loan
{
    public string id;
    public string bookId;
    public string memberId;
    public string loanDate;    // yyyy-MM-dd
    public string dueDate;     // yyyy-MM-dd
    public string returnDate;  // empty = not returned yet
    public int renewals;       // how many times the loan was extended

    public bool IsReturned { get { return !string.IsNullOrEmpty(returnDate); } }

    public Loan() { }

    public Loan(string bookId, string memberId, int days)
    {
        id = Guid.NewGuid().ToString();
        this.bookId = bookId;
        this.memberId = memberId;
        loanDate = Format(DateTime.Now.Date);
        dueDate = Format(DateTime.Now.Date.AddDays(days));
        returnDate = "";
    }

    // InvariantCulture so devices with a Persian/Arabic calendar still save ISO dates
    public static string Today() { return Format(DateTime.Now.Date); }

    public static string Format(DateTime d)
    {
        return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static DateTime Parse(string s)
    {
        DateTime d;
        if (DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            return d;
        return DateTime.Now.Date;
    }

    // days after the due date (until the return date, or until today when still lent out)
    public int DaysOverdue()
    {
        DateTime end = IsReturned ? Parse(returnDate) : DateTime.Now.Date;
        int n = (int)(end - Parse(dueDate)).TotalDays;
        return n > 0 ? n : 0;
    }

    public bool IsOverdue { get { return !IsReturned && DaysOverdue() > 0; } }

    // days until the due date (negative = late)
    public int DaysLeft()
    {
        return (int)(Parse(dueDate) - DateTime.Now.Date).TotalDays;
    }
}
