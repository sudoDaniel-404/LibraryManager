using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Members page: search, add / edit / delete, lending, details with loan history and fines.
public partial class LibraryApp
{
    Transform membersList;
    InputField mSearch;

    GameObject BuildMembersPage(Transform parent)
    {
        RectTransform root;
        Transform c = UIKit.VScroll(parent, out root, true);
        mSearch = SearchBox(c, "Search name, phone or email", RefreshMembers);
        membersList = UIKit.Col(c, 22);
        return AddPage(root);
    }

    void RefreshMembers()
    {
        if (membersList == null) return;
        UIKit.Clear(membersList);
        string q = mSearch.text.Trim().ToLowerInvariant();
        int shown = 0;
        foreach (Member m in DataManager.Data.members.OrderBy(x => x.fullName, StringComparer.OrdinalIgnoreCase))
        {
            if (q != "" && !(m.fullName.ToLowerInvariant().Contains(q) || m.phone.ToLowerInvariant().Contains(q) ||
                             m.email.ToLowerInvariant().Contains(q)))
                continue;
            shown++;
            MemberCard(membersList, m);
        }
        if (shown == 0)
        {
            if (DataManager.Data.members.Count == 0) EmptyState(membersList, "No members yet", "Tap + to add your first member");
            else EmptyState(membersList, "No members found", "Try another search");
        }
        RefreshHeader();
    }

    void MemberCard(Transform parent, Member m)
    {
        string id = m.id;
        RectTransform card = UIKit.Card(parent);
        Button open = card.gameObject.AddComponent<Button>();
        open.targetGraphic = card.GetComponent<Image>();
        open.transition = Selectable.Transition.None;
        open.onClick.AddListener(() => MemberDetail(id));

        Color accent = Theme.CategoryColor(m.fullName);
        Transform top = UIKit.Row(card, 24, TextAnchor.MiddleLeft, false);
        UIKit.Avatar(top, Initial(m.fullName), accent, 112);
        RectTransform col = UIKit.Col(top, 6);
        UIKit.Flex(col, 1);
        UIKit.Label(col, m.fullName, 40, Theme.Text, TextAnchor.MiddleLeft, true);
        string contact = !string.IsNullOrEmpty(m.phone) ? m.phone : (!string.IsNullOrEmpty(m.email) ? m.email : "No contact info");
        UIKit.Label(col, contact, 31, Theme.Sub);

        Transform badges = UIKit.Row(card, 12, TextAnchor.MiddleLeft, false);
        int active = DataManager.ActiveLoansOfMember(m.id).Count;
        UIKit.Badge(badges, active == 0 ? "No books out" : active + (active == 1 ? " book out" : " books out"),
                    active == 0 ? Theme.Sub : Theme.Blue, Theme.Soft(active == 0 ? Theme.Sub : Theme.Blue));
        float fine = DataManager.OutstandingFines(m.id);
        if (DataManager.Data.loans.Any(l => l.memberId == m.id && l.IsOverdue))
            UIKit.Badge(badges, fine > 0f ? "Overdue  " + Money(fine) : "Overdue", Theme.Red, Theme.Soft(Theme.Red));

        Transform btns = UIKit.Row(card, 12, TextAnchor.MiddleCenter, true);
        UIKit.Btn(btns, "Lend", Theme.Green, () => LendToMember(id), 84, 32);
        UIKit.Btn(btns, "Edit", Theme.SurfaceAlt, () => MemberForm(DataManager.GetMember(id)), 84, 32, Theme.Text);
        UIKit.Btn(btns, "Delete", Theme.Soft(Theme.Red), () => DeleteMember(id), 84, 32, Theme.Red);
    }

    void DeleteMember(string id)
    {
        Member m = DataManager.GetMember(id);
        if (m == null) return;
        Confirm("Delete member", "Delete " + m.fullName + "? This cannot be undone.", "Delete", Theme.Red, () =>
        {
            string err = DataManager.DeleteMember(id);
            Result(err, "Member deleted");
            RefreshCurrent();
        });
    }

    void LendToMember(string memberId)
    {
        Member m = DataManager.GetMember(memberId);
        if (m == null) return;
        if (DataManager.Data.books.Count == 0) { Toast("Add a book first (Books tab)", 2); return; }
        PickBook("Lend to " + m.fullName, book => DoLend(book.id, memberId));
    }

    // ---------------------------------------------------------------- add / edit form
    void MemberForm(Member edit)
    {
        Modal m = OpenModal(edit == null ? "Add a member" : "Edit member", true);
        InputField fName = UIKit.Field(m.body, "Full name");
        InputField fPhone = UIKit.Field(m.body, "Phone", InputField.ContentType.Standard, TouchScreenKeyboardType.PhonePad);
        InputField fEmail = UIKit.Field(m.body, "Email (optional)", InputField.ContentType.EmailAddress);
        if (edit != null)
        {
            fName.text = edit.fullName;
            fPhone.text = edit.phone;
            fEmail.text = edit.email;
        }

        UIKit.Btn(m.footer, "Cancel", Theme.SurfaceAlt, CloseModal, 100, 36, Theme.Text);
        UIKit.Btn(m.footer, "Save", Theme.Primary, () =>
        {
            string name = fName.text.Trim();
            if (name == "") { Toast("Name is required", 1); return; }
            if (edit == null)
            {
                DataManager.AddMember(new Member(name, fPhone.text.Trim(), fEmail.text.Trim()));
                Toast("Member added");
            }
            else
            {
                string err = DataManager.UpdateMember(edit.id, name, fPhone.text.Trim(), fEmail.text.Trim());
                if (err != null) { Toast(err, 1); return; }
                Toast("Member updated");
            }
            CloseModal();
            RefreshCurrent();
        }, 100, 36);
    }

    // ---------------------------------------------------------------- details
    void MemberDetail(string id)
    {
        Member mem = DataManager.GetMember(id);
        if (mem == null) return;
        Modal m = OpenModal(mem.fullName, true);

        if (!string.IsNullOrEmpty(mem.phone)) InfoRow(m.body, "Phone", mem.phone);
        if (!string.IsNullOrEmpty(mem.email)) InfoRow(m.body, "Email", mem.email);
        InfoRow(m.body, "Member since", mem.joinDate);
        List<Loan> loans = DataManager.LoansOfMember(id);
        InfoRow(m.body, "Total loans", loans.Count.ToString());
        float fine = DataManager.OutstandingFines(id);
        if (fine > 0f) InfoRow(m.body, "Fines running", Money(fine));

        UIKit.Spacer(m.body, 6);
        UIKit.Label(m.body, "Loans", 38, Theme.Text, TextAnchor.MiddleLeft, true);
        if (loans.Count == 0) UIKit.Label(m.body, "No loans yet.", 32, Theme.Sub);
        foreach (Loan l in loans.Take(10)) HistoryRow(m.body, l, false);

        UIKit.Btn(m.footer, "Close", Theme.SurfaceAlt, CloseModal, 100, 36, Theme.Text);
        UIKit.Btn(m.footer, "Lend", Theme.Green, () => { CloseModal(); LendToMember(id); }, 100, 36);
    }
}
