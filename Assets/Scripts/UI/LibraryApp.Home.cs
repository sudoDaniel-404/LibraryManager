using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Home page: numbers at a glance, quick actions, overdue and due-soon loans, most borrowed books.
public partial class LibraryApp
{
    Transform homeBody;

    GameObject BuildHomePage(Transform parent)
    {
        RectTransform root;
        homeBody = UIKit.VScroll(parent, out root, true);
        return AddPage(root);
    }

    void RefreshHome()
    {
        UIKit.Clear(homeBody);
        LibraryData d = DataManager.Data;

        if (d.books.Count == 0 && d.members.Count == 0)
        {
            RectTransform welcome = UIKit.Card(homeBody);
            UIKit.Label(welcome, "Welcome to your library", 46, Theme.Text, TextAnchor.MiddleLeft, true);
            UIKit.Label(welcome, "Start by adding a few books and members, or load some sample data to look around.", 34, Theme.Sub, TextAnchor.UpperLeft);
            UIKit.Btn(welcome, "Add a book", Theme.Primary, () => BookForm(null));
            UIKit.Btn(welcome, "Load sample data", Theme.SurfaceAlt, () =>
            {
                DataManager.AddSampleData();
                Toast("Sample data added");
                RefreshCurrent();
            }, 100, 36, Theme.Text);
            return;
        }

        int overdue = DataManager.OverdueCount();
        Transform r1 = UIKit.Row(homeBody, 20, TextAnchor.MiddleLeft, true);
        StatCard(r1, d.books.Count.ToString(), "Book titles", Theme.Primary);
        StatCard(r1, DataManager.AvailableCopies() + "/" + DataManager.TotalCopies(), "Copies in", Theme.Green);
        Transform r2 = UIKit.Row(homeBody, 20, TextAnchor.MiddleLeft, true);
        StatCard(r2, d.members.Count.ToString(), "Members", Theme.Blue);
        StatCard(r2, DataManager.ActiveLoans().Count.ToString(), "Active loans", Theme.Orange);
        Transform r3 = UIKit.Row(homeBody, 20, TextAnchor.MiddleLeft, true);
        StatCard(r3, overdue.ToString(), "Overdue", overdue > 0 ? Theme.Red : Theme.Green);
        StatCard(r3, Money(DataManager.OutstandingFines()), "Fines running", DataManager.OutstandingFines() > 0f ? Theme.Red : Theme.Green);

        // quick actions
        Transform qa = UIKit.Row(homeBody, 16, TextAnchor.MiddleCenter, true);
        UIKit.Btn(qa, "New loan", Theme.Primary, NewLoanFlow, 96, 32);
        UIKit.Btn(qa, "Add book", Theme.SurfaceAlt, () => BookForm(null), 96, 32, Theme.Text);
        UIKit.Btn(qa, "Add member", Theme.SurfaceAlt, () => MemberForm(null), 96, 32, Theme.Text);

        // overdue loans
        Section(homeBody, "Overdue");
        List<Loan> late = d.loans.Where(l => l.IsOverdue).OrderByDescending(l => l.DaysOverdue()).ToList();
        if (late.Count == 0)
        {
            RectTransform ok = UIKit.Card(homeBody, false);
            UIKit.Label(ok, "All clear. Nothing is overdue.", 34, Theme.Green, TextAnchor.MiddleLeft, true);
        }
        for (int i = 0; i < late.Count && i < 4; i++) MiniLoan(late[i], Theme.Red);
        if (late.Count > 4)
            UIKit.Btn(homeBody, "See all " + late.Count + " overdue", Theme.Soft(Theme.Red), () => { lFilter = 1; ShowTab(3); }, 88, 32, Theme.Red);

        // due in the next three days
        List<Loan> soon = d.loans.Where(l => !l.IsReturned && !l.IsOverdue && l.DaysLeft() <= 3).OrderBy(l => l.DaysLeft()).ToList();
        if (soon.Count > 0)
        {
            Section(homeBody, "Due soon");
            for (int i = 0; i < soon.Count && i < 4; i++) MiniLoan(soon[i], Theme.Orange);
        }

        // most borrowed books
        List<Book> popular = d.books.Where(b => DataManager.TimesBorrowed(b.id) > 0)
                                    .OrderByDescending(b => DataManager.TimesBorrowed(b.id)).Take(4).ToList();
        if (popular.Count > 0)
        {
            Section(homeBody, "Most borrowed");
            RectTransform card = UIKit.Card(homeBody);
            int max = DataManager.TimesBorrowed(popular[0].id);
            foreach (Book b in popular)
            {
                int n = DataManager.TimesBorrowed(b.id);
                Transform row = UIKit.Row(card, 14, TextAnchor.MiddleLeft, false);
                Text name = UIKit.Label(row, b.title, 32, Theme.Text);
                UIKit.Flex(name, 1);
                UIKit.Label(row, n + (n == 1 ? " loan" : " loans"), 28, Theme.Sub, TextAnchor.MiddleRight);
                UIKit.Bar(card, n / (float)max, Theme.CategoryColor(b.category));
            }
        }
    }

    void StatCard(Transform row, string value, string label, Color accent)
    {
        RectTransform card = UIKit.Card(row);
        UIKit.Flex(card, 1);
        UIKit.Label(card, value, 62, accent, TextAnchor.MiddleLeft, true);
        UIKit.Label(card, label, 30, Theme.Sub);
    }

    // a compact loan card (book, member and how late / soon)
    void MiniLoan(Loan l, Color accent)
    {
        Book b = DataManager.GetBook(l.bookId);
        Member m = DataManager.GetMember(l.memberId);
        RectTransform card = UIKit.Card(homeBody);
        Transform row = UIKit.Row(card, 20, TextAnchor.MiddleLeft, false);
        UIKit.Avatar(row, Initial(b != null ? b.title : "?"), accent, 90);
        RectTransform col = UIKit.Col(row, 4);
        UIKit.Flex(col, 1);
        UIKit.Label(col, b != null ? b.title : "(deleted book)", 36, Theme.Text, TextAnchor.MiddleLeft, true);
        UIKit.Label(col, m != null ? m.fullName : "(deleted member)", 30, Theme.Sub);

        string status;
        if (l.IsOverdue)
        {
            int days = l.DaysOverdue();
            status = days + (days == 1 ? " day late" : " days late");
            float fine = DataManager.FineFor(l);
            if (fine > 0f) status += "  •  " + Money(fine);
        }
        else
        {
            int left = l.DaysLeft();
            status = left == 0 ? "Due today" : (left == 1 ? "Due tomorrow" : "Due in " + left + " days");
        }
        UIKit.Label(row, status, 28, accent, TextAnchor.MiddleRight, true);
        Button click = card.gameObject.AddComponent<Button>();
        click.targetGraphic = card.GetComponent<Image>();
        click.transition = Selectable.Transition.None;
        click.onClick.AddListener(() => { lFilter = l.IsOverdue ? 1 : 0; ShowTab(3); });
    }
}
