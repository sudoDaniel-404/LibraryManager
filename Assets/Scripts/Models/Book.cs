using System;
using System.Globalization;

[Serializable]
public class Book
{
    public string id;
    public string title;
    public string author;
    public string category;
    public string isbn;
    public int totalCopies;
    public int availableCopies;
    public string addedDate;   // yyyy-MM-dd

    public Book() { }

    public Book(string title, string author, int copies, string category = "Other", string isbn = "")
    {
        id = Guid.NewGuid().ToString();
        this.title = title;
        this.author = author;
        this.category = string.IsNullOrEmpty(category) ? "Other" : category;
        this.isbn = isbn ?? "";
        totalCopies = copies;
        availableCopies = copies;
        addedDate = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public int OnLoan { get { return totalCopies - availableCopies; } }
}
