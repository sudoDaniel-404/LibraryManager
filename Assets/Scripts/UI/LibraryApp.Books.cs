using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Books page: search, filters, sorting, add / edit / delete, lending and book details.
public partial class LibraryApp
{
    Transform booksChips, booksList;
    InputField bSearch;
    int bFilter;            // 0 all, 1 available, 2 lent out
    string bCategory = "";  // "" = every category
    int bSort;              // 0 A-Z, 1 newest, 2 most borrowed

    GameObject BuildBooksPage(Transform parent)
    {
        RectTransform root;
        Transform c = UIKit.VScroll(parent, out root, true);
        bSearch = SearchBox(c, "Search title, author or ISBN", RefreshBooks);
        booksChips = UIKit.Col(c, 14);
        booksList = UIKit.Col(c, 22);
        return AddPage(root);
    }

    void RefreshBooks()
    {
        if (booksList == null) return;

        // ---- filter chips
        UIKit.Clear(booksChips);
        Transform r1 = UIKit.Row(booksChips, 12, TextAnchor.MiddleLeft, false);
        string[] filters = { "All", "Available", "Lent out" };
        for (int i = 0; i < filters.Length; i++)
        {
            int idx = i;
            UIKit.Chip(r1, filters[i], bFilter == i, () => { bFilter = idx; RefreshBooks(); });
        }
        Transform cats = UIKit.HScroll(booksChips, 80);
        UIKit.Chip(cats, "All categories", bCategory == "", () => { bCategory = ""; RefreshBooks(); });
        foreach (string cat in DataManager.Categories())
        {
            string cname = cat;
            UIKit.Chip(cats, cat, bCategory == cat, () => { bCategory = cname; RefreshBooks(); });
        }
        Transform r3 = UIKit.Row(booksChips, 12, TextAnchor.MiddleLeft, false);
        UIKit.Label(r3, "Sort", 30, Theme.Sub);
        string[] sorts = { "A-Z", "Newest", "Most borrowed" };
        for (int i = 0; i < sorts.Length; i++)
        {
            int idx = i;
            UIKit.Chip(r3, sorts[i], bSort == i, () => { bSort = idx; RefreshBooks(); }, 28);
        }

        // ---- list
        UIKit.Clear(booksList);
        string q = bSearch.text.Trim().ToLowerInvariant();
        List<Book> list = new List<Book>();
        foreach (Book b in DataManager.Data.books)
        {
            if (bFilter == 1 && b.availableCopies < 1) continue;
            if (bFilter == 2 && b.OnLoan < 1) continue;
            if (bCategory != "" && b.category != bCategory) continue;
            if (q != "" && !(b.title.ToLowerInvariant().Contains(q) || b.author.ToLowerInvariant().Contains(q) ||
                             b.isbn.ToLowerInvariant().Contains(q)))
                continue;
            list.Add(b);
        }

        if (bSort == 0) list = list.OrderBy(b => b.title, StringComparer.OrdinalIgnoreCase).ToList();
        else if (bSort == 1) { list.Reverse(); list = list.OrderByDescending(b => b.addedDate).ToList(); }
        else list = list.OrderByDescending(b => DataManager.TimesBorrowed(b.id)).ThenBy(b => b.title, StringComparer.OrdinalIgnoreCase).ToList();

        foreach (Book b in list) BookCard(booksList, b);

        if (list.Count == 0)
        {
            if (DataManager.Data.books.Count == 0) EmptyState(booksList, "No books yet", "Tap + to add your first book");
            else EmptyState(booksList, "No books found", "Try another search or filter");
        }
        RefreshHeader();
    }

    void BookCard(Transform parent, Book b)
    {
        string id = b.id;
        RectTransform card = UIKit.Card(parent);
        Button open = card.gameObject.AddComponent<Button>();
        open.targetGraphic = card.GetComponent<Image>();
        open.transition = Selectable.Transition.None;
        open.onClick.AddListener(() => BookDetail(id));

        Color accent = Theme.CategoryColor(b.category);
        Transform top = UIKit.Row(card, 24, TextAnchor.MiddleLeft, false);
        UIKit.Avatar(top, Initial(b.title), accent, 112);
        RectTransform col = UIKit.Col(top, 6);
        UIKit.Flex(col, 1);
        UIKit.Label(col, b.title, 40, Theme.Text, TextAnchor.MiddleLeft, true);
        UIKit.Label(col, string.IsNullOrEmpty(b.author) ? "Unknown author" : b.author, 31, Theme.Sub);

        Transform badges = UIKit.Row(card, 12, TextAnchor.MiddleLeft, false);
        UIKit.Badge(badges, b.category, accent, Theme.Soft(accent));
        bool free = b.availableCopies > 0;
        UIKit.Badge(badges, free ? b.availableCopies + " of " + b.totalCopies + " in" : "All lent out",
                    free ? Theme.Green : Theme.Red, Theme.Soft(free ? Theme.Green : Theme.Red));

        Transform btns = UIKit.Row(card, 12, TextAnchor.MiddleCenter, true);
        Button lend = UIKit.Btn(btns, "Lend", Theme.Green, () => LendBookTo(id), 84, 32);
        if (!free) UIKit.Disable(lend);
        UIKit.Btn(btns, "Edit", Theme.SurfaceAlt, () => BookForm(DataManager.GetBook(id)), 84, 32, Theme.Text);
        UIKit.Btn(btns, "Delete", Theme.Soft(Theme.Red), () => DeleteBook(id), 84, 32, Theme.Red);
    }

    void DeleteBook(string id)
    {
        Book b = DataManager.GetBook(id);
        if (b == null) return;
        Confirm("Delete book", "Delete \"" + b.title + "\"? This cannot be undone.", "Delete", Theme.Red, () =>
        {
            string err = DataManager.DeleteBook(id);
            Result(err, "Book deleted");
            RefreshCurrent();
        });
    }

    // ---------------------------------------------------------------- add / edit form
    void BookForm(Book edit)
    {
        Modal m = OpenModal(edit == null ? "Add a book" : "Edit book", true);
        InputField fTitle = UIKit.Field(m.body, "Title");
        InputField fAuthor = UIKit.Field(m.body, "Author");
        InputField fIsbn = UIKit.Field(m.body, "ISBN (optional)", InputField.ContentType.Standard, TouchScreenKeyboardType.NumbersAndPunctuation);

        string category = "Other";
        int copies = 1;
        int minCopies = 1;
        if (edit != null)
        {
            fTitle.text = edit.title;
            fAuthor.text = edit.author;
            fIsbn.text = edit.isbn;
            category = edit.category;
            copies = edit.totalCopies;
            minCopies = Mathf.Max(1, edit.OnLoan);
        }

        UIKit.Label(m.body, "Category", 32, Theme.Sub);
        UIKit.ChipGrid(m.body, DataManager.Categories(), 3, category, n => category = n, 28);

        UIKit.Label(m.body, "Copies", 32, Theme.Sub);
        Transform step = UIKit.Row(m.body, 20, TextAnchor.MiddleCenter, false);
        Text countText = null;
        Button minus = UIKit.Btn(step, "-", Theme.SurfaceAlt, () => { copies = Mathf.Max(minCopies, copies - 1); countText.text = copies.ToString(); }, 100, 50, Theme.Text);
        UIKit.Size(minus, 140f, 100f);
        countText = UIKit.Label(step, copies.ToString(), 56, Theme.Text, TextAnchor.MiddleCenter, true);
        UIKit.Size(countText, 160f, 100f);
        Button plus = UIKit.Btn(step, "+", Theme.SurfaceAlt, () => { copies = Mathf.Min(99, copies + 1); countText.text = copies.ToString(); }, 100, 50, Theme.Text);
        UIKit.Size(plus, 140f, 100f);

        UIKit.Btn(m.footer, "Cancel", Theme.SurfaceAlt, CloseModal, 100, 36, Theme.Text);
        UIKit.Btn(m.footer, "Save", Theme.Primary, () =>
        {
            string title = fTitle.text.Trim();
            if (title == "") { Toast("Title is required", 1); return; }
            string author = fAuthor.text.Trim();
            string isbn = fIsbn.text.Trim();
            if (edit == null)
            {
                DataManager.AddBook(new Book(title, author, copies, category, isbn));
                Toast("Book added");
            }
            else
            {
                string err = DataManager.UpdateBook(edit.id, title, author, category, isbn, copies);
                if (err != null) { Toast(err, 1); return; }
                Toast("Book updated");
            }
            CloseModal();
            RefreshCurrent();
        }, 100, 36);
    }

    // ---------------------------------------------------------------- details
    void BookDetail(string id)
    {
        Book b = DataManager.GetBook(id);
        if (b == null) return;
        Modal m = OpenModal(b.title, true);
        Color accent = Theme.CategoryColor(b.category);

        InfoRow(m.body, "Author", string.IsNullOrEmpty(b.author) ? "Unknown" : b.author);
        InfoRow(m.body, "Category", b.category);
        if (!string.IsNullOrEmpty(b.isbn)) InfoRow(m.body, "ISBN", b.isbn);
        InfoRow(m.body, "Copies", b.availableCopies + " in, " + b.OnLoan + " out, " + b.totalCopies + " total");
        InfoRow(m.body, "Added", b.addedDate);
        InfoRow(m.body, "Borrowed", DataManager.TimesBorrowed(b.id) + " times");

        List<Loan> loans = DataManager.LoansOfBook(b.id);
        UIKit.Spacer(m.body, 6);
        UIKit.Label(m.body, "Loan history", 38, Theme.Text, TextAnchor.MiddleLeft, true);
        if (loans.Count == 0) UIKit.Label(m.body, "This book has never been lent.", 32, Theme.Sub);
        foreach (Loan l in loans.Take(10)) HistoryRow(m.body, l, true);

        UIKit.Btn(m.footer, "Close", Theme.SurfaceAlt, CloseModal, 100, 36, Theme.Text);
        Button lend = UIKit.Btn(m.footer, "Lend", Theme.Green, () => { CloseModal(); LendBookTo(id); }, 100, 36);
        if (b.availableCopies < 1) UIKit.Disable(lend);
    }

    // one line of a history list (who borrowed / what was borrowed, and the state)
    void HistoryRow(Transform parent, Loan l, bool showMember)
    {
        Book b = DataManager.GetBook(l.bookId);
        Member mem = DataManager.GetMember(l.memberId);
        string name = showMember ? (mem != null ? mem.fullName : "(deleted member)") : (b != null ? b.title : "(deleted book)");

        string state;
        Color c;
        if (l.IsReturned) { state = "Returned " + l.returnDate; c = Theme.Sub; }
        else if (l.IsOverdue) { state = "Overdue, due " + l.dueDate; c = Theme.Red; }
        else { state = "Due " + l.dueDate; c = Theme.Green; }

        RectTransform card = UIKit.Card(parent, false);
        card.GetComponent<Image>().color = Theme.SurfaceAlt;
        UIKit.Label(card, name, 34, Theme.Text, TextAnchor.MiddleLeft, true);
        UIKit.Label(card, l.loanDate + "  >  " + state, 28, c);
    }

    // ---------------------------------------------------------------- lending
    void LendBookTo(string bookId)
    {
        Book b = DataManager.GetBook(bookId);
        if (b == null) return;
        if (b.availableCopies < 1) { Toast("No copies available", 1); return; }
        if (DataManager.Data.members.Count == 0) { Toast("Add a member first (Members tab)", 2); return; }
        PickMember("Lend \"" + b.title + "\" to", mem => DoLend(bookId, mem.id));
    }

    void DoLend(string bookId, string memberId)
    {
        string err = DataManager.Lend(bookId, memberId, DataManager.Settings.loanDays);
        Result(err, "Lent for " + DataManager.Settings.loanDays + " days");
        RefreshCurrent();
    }

    // book -> member -> loan (used by the + button on the Loans page)
    void NewLoanFlow()
    {
        if (DataManager.Data.members.Count == 0) { Toast("Add a member first (Members tab)", 2); return; }
        PickBook("Choose a book", book => PickMember("Lend \"" + book.title + "\" to", mem => DoLend(book.id, mem.id)));
    }

    void PickBook(string title, Action<Book> done)
    {
        Modal m = OpenModal(title, true);
        InputField search = UIKit.Field(m.top, "Search available books");
        Transform list = m.body;
        Action fill = () =>
        {
            UIKit.Clear(list);
            string q = search.text.Trim().ToLowerInvariant();
            int shown = 0;
            foreach (Book b in DataManager.Data.books.OrderBy(x => x.title, StringComparer.OrdinalIgnoreCase))
            {
                if (b.availableCopies < 1) continue;
                if (q != "" && !(b.title.ToLowerInvariant().Contains(q) || b.author.ToLowerInvariant().Contains(q))) continue;
                shown++;
                Book book = b;
                UIKit.Btn(list, b.title + "   (" + b.availableCopies + " in)", Theme.SurfaceAlt, () => { CloseModal(); done(book); }, 96, 32, Theme.Text);
            }
            if (shown == 0) UIKit.Label(list, "No available books", 34, Theme.Sub, TextAnchor.MiddleCenter);
        };
        search.onValueChanged.AddListener(_ => fill());
        fill();
        UIKit.Btn(m.footer, "Cancel", Theme.SurfaceAlt, CloseModal, 100, 36, Theme.Text);
    }

    void PickMember(string title, Action<Member> done)
    {
        Modal m = OpenModal(title, true);
        InputField search = UIKit.Field(m.top, "Search members");
        Transform list = m.body;
        Action fill = () =>
        {
            UIKit.Clear(list);
            string q = search.text.Trim().ToLowerInvariant();
            int shown = 0;
            foreach (Member mem in DataManager.Data.members.OrderBy(x => x.fullName, StringComparer.OrdinalIgnoreCase))
            {
                if (q != "" && !(mem.fullName.ToLowerInvariant().Contains(q) || mem.phone.Contains(q))) continue;
                shown++;
                Member member = mem;
                int active = DataManager.ActiveLoansOfMember(mem.id).Count;
                UIKit.Btn(list, mem.fullName + "   (" + active + " out)", Theme.SurfaceAlt, () => { CloseModal(); done(member); }, 96, 32, Theme.Text);
            }
            if (shown == 0) UIKit.Label(list, "No members found", 34, Theme.Sub, TextAnchor.MiddleCenter);
        };
        search.onValueChanged.AddListener(_ => fill());
        fill();
        UIKit.Btn(m.footer, "Cancel", Theme.SurfaceAlt, CloseModal, 100, 36, Theme.Text);
    }
}
