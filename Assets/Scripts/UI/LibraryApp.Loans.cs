using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Loans page: filters, search, return, renew, overdue highlighting and fines.
public partial class LibraryApp
{
    Transform loansChips, loansList;
    InputField lSearch;
    int lFilter;   // 0 active, 1 overdue, 2 returned, 3 all

    GameObject BuildLoansPage(Transform parent)
    {
        RectTransform root;
        Transform c = UIKit.VScroll(parent, out root, true);
        lSearch = SearchBox(c, "Search book or member", RefreshLoans);
        loansChips = UIKit.Col(c, 14);
        loansList = UIKit.Col(c, 22);
        return AddPage(root);
    }

    void RefreshLoans()
    {
        if (loansList == null) return;

        UIKit.Clear(loansChips);
        Transform chips = UIKit.HScroll(loansChips, 80);
        string[] names = { "Active", "Overdue", "Returned", "All" };
        for (int i = 0; i < names.Length; i++)
        {
            int idx = i;
            string label = names[i];
            if (i == 1)
            {
                int n = DataManager.OverdueCount();
                if (n > 0) label += " (" + n + ")";
            }
            UIKit.Chip(chips, label, lFilter == i, () => { lFilter = idx; RefreshLoans(); });
        }

        UIKit.Clear(loansList);
        string q = lSearch.text.Trim().ToLowerInvariant();
        List<Loan> all = DataManager.Data.loans.ToList();
        all.Reverse();   // newest first

        List<Loan> list = new List<Loan>();
        foreach (Loan l in all)
        {
            if (lFilter == 0 && l.IsReturned) continue;
            if (lFilter == 1 && !l.IsOverdue) continue;
            if (lFilter == 2 && !l.IsReturned) continue;
            if (q != "")
            {
                Book b = DataManager.GetBook(l.bookId);
                Member m = DataManager.GetMember(l.memberId);
                string text = ((b != null ? b.title : "") + " " + (m != null ? m.fullName : "")).ToLowerInvariant();
                if (!text.Contains(q)) continue;
            }
            list.Add(l);
        }
        // overdue first, then by due date
        if (lFilter != 2)
            list = list.OrderBy(l => l.IsReturned ? 1 : 0).ThenBy(l => l.IsOverdue ? 0 : 1).ThenBy(l => l.dueDate).ToList();

        foreach (Loan l in list) LoanCard(loansList, l);

        if (list.Count == 0)
        {
            if (DataManager.Data.loans.Count == 0) EmptyState(loansList, "No loans yet", "Tap + to lend a book");
            else EmptyState(loansList, "Nothing here", "No loans match this filter");
        }
        RefreshHeader();
    }

    void LoanCard(Transform parent, Loan l)
    {
        string loanId = l.id;
        Book book = DataManager.GetBook(l.bookId);
        Member member = DataManager.GetMember(l.memberId);

        Color accent = l.IsReturned ? Theme.Sub : (l.IsOverdue ? Theme.Red : Theme.Green);
        RectTransform card = UIKit.Card(parent);

        Transform top = UIKit.Row(card, 24, TextAnchor.MiddleLeft, false);
        UIKit.Avatar(top, Initial(book != null ? book.title : "?"), accent, 104);
        RectTransform col = UIKit.Col(top, 6);
        UIKit.Flex(col, 1);
        UIKit.Label(col, book != null ? book.title : "(deleted book)", 38, Theme.Text, TextAnchor.MiddleLeft, true);
        UIKit.Label(col, member != null ? member.fullName : "(deleted member)", 31, Theme.Sub);

        Transform badges = UIKit.Row(card, 12, TextAnchor.MiddleLeft, false);
        if (l.IsReturned)
        {
            UIKit.Badge(badges, "Returned " + l.returnDate, Theme.Sub, Theme.SurfaceAlt);
        }
        else if (l.IsOverdue)
        {
            int days = l.DaysOverdue();
            UIKit.Badge(badges, "OVERDUE " + days + (days == 1 ? " day" : " days"), Theme.Red, Theme.Soft(Theme.Red));
        }
        else
        {
            int left = l.DaysLeft();
            Color c = left <= 2 ? Theme.Orange : Theme.Green;
            UIKit.Badge(badges, left == 0 ? "Due today" : "Due " + l.dueDate + "  (" + left + "d)", c, Theme.Soft(c));
        }
        float fine = DataManager.FineFor(l);
        if (fine > 0f) UIKit.Badge(badges, "Fine " + Money(fine), Theme.Red, Theme.Soft(Theme.Red));
        if (l.renewals > 0) UIKit.Badge(badges, "Renewed " + l.renewals + "x", Theme.Blue, Theme.Soft(Theme.Blue));

        UIKit.Label(card, "Lent " + l.loanDate + (l.IsReturned ? "" : "   •   Due " + l.dueDate), 28, Theme.Sub);

        if (!l.IsReturned)
        {
            Transform btns = UIKit.Row(card, 12, TextAnchor.MiddleCenter, true);
            UIKit.Btn(btns, "Return", Theme.Primary, () =>
            {
                Loan loan = DataManager.Data.loans.FirstOrDefault(x => x.id == loanId);
                float f = loan != null ? DataManager.FineFor(loan) : 0f;
                string err = DataManager.Return(loanId);
                if (err != null) Toast(err, 1);
                else Toast(f > 0f ? "Returned. Fine to collect: " + Money(f) : "Book returned", f > 0f ? 2 : 0);
                RefreshCurrent();
            }, 88, 32);
            Button renew = UIKit.Btn(btns, "Renew +" + DataManager.Settings.renewDays + "d", Theme.SurfaceAlt, () =>
            {
                Result(DataManager.Renew(loanId), "Extended by " + DataManager.Settings.renewDays + " days");
                RefreshCurrent();
            }, 88, 32, Theme.Text);
            if (!DataManager.CanRenew(l)) UIKit.Disable(renew);
        }
    }
}
