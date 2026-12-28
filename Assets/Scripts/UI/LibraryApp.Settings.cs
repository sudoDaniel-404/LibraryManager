using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

// Settings page: lending rules, dark mode, backup and restore, sample data, reset.
public partial class LibraryApp
{
    Transform settingsBody;
    string lastBackupPath = "";

    GameObject BuildSettingsPage(Transform parent)
    {
        RectTransform root;
        settingsBody = UIKit.VScroll(parent, out root, true);
        return AddPage(root);
    }

    void RefreshSettings()
    {
        UIKit.Clear(settingsBody);
        AppSettings s = DataManager.Settings;

        // ---- lending rules
        Section(settingsBody, "Lending rules");
        RectTransform rules = UIKit.Card(settingsBody);
        rules.GetComponent<VerticalLayoutGroup>().spacing = 18;

        UIKit.Label(rules, "Loan period", 32, Theme.Sub);
        string[] days = { "7 days", "14 days", "21 days", "30 days" };
        UIKit.ChipGrid(rules, days, 4, s.loanDays + " days", n =>
        {
            s.loanDays = int.Parse(n.Split(' ')[0]);
            DataManager.Save();
        }, 28);

        UIKit.Label(rules, "Fine for every overdue day", 32, Theme.Sub);
        string[] fines = { "None", "0.25", "0.50", "1.00", "2.00" };
        UIKit.ChipGrid(rules, fines, 5, FineName(s.finePerDay), n =>
        {
            s.finePerDay = n == "None" ? 0f : float.Parse(n, CultureInfo.InvariantCulture);
            DataManager.Save();
        }, 28);

        UIKit.Label(rules, "Renewals allowed per loan", 32, Theme.Sub);
        string[] renewals = { "0", "1", "2", "3" };
        UIKit.ChipGrid(rules, renewals, 4, s.maxRenewals.ToString(), n =>
        {
            s.maxRenewals = int.Parse(n);
            DataManager.Save();
        }, 28);

        UIKit.Label(rules, "Books one member can borrow", 32, Theme.Sub);
        string[] limits = { "3", "5", "8", "10" };
        UIKit.ChipGrid(rules, limits, 4, s.maxLoansPerMember.ToString(), n =>
        {
            s.maxLoansPerMember = int.Parse(n);
            DataManager.Save();
        }, 28);

        // ---- appearance
        Section(settingsBody, "Appearance");
        Switch(settingsBody, "Dark mode", s.darkMode, on =>
        {
            s.darkMode = on;
            DataManager.Save();
            RebuildUI();
        });

        // ---- backup
        Section(settingsBody, "Backup");
        RectTransform backup = UIKit.Card(settingsBody);
        UIKit.Label(backup, "Backups are plain JSON text. Copy one to the clipboard, paste it into a note or message to keep it safe, and restore it later.", 30, Theme.Sub, TextAnchor.UpperLeft);
        UIKit.Btn(backup, "Copy backup to clipboard", Theme.Primary, () =>
        {
            GUIUtility.systemCopyBuffer = DataManager.ExportJson();
            Toast("Backup copied to the clipboard");
        });
        UIKit.Btn(backup, "Restore from clipboard", Theme.SurfaceAlt, () =>
        {
            Confirm("Restore backup", "This replaces all current books, members and loans with the backup from the clipboard.", "Restore", Theme.Primary, () =>
            {
                string err = DataManager.ImportJson(GUIUtility.systemCopyBuffer);
                Result(err, "Backup restored");
                RefreshCurrent();
            });
        }, 100, 36, Theme.Text);
        UIKit.Btn(backup, "Save backup file on this device", Theme.SurfaceAlt, () =>
        {
            try
            {
                lastBackupPath = DataManager.SaveBackupFile();
                Toast("Backup file saved");
                RefreshSettings();
            }
            catch (Exception e)
            {
                Toast("Could not save: " + e.Message, 1);
            }
        }, 100, 36, Theme.Text);
        if (lastBackupPath != "") UIKit.Label(backup, lastBackupPath, 24, Theme.Sub, TextAnchor.UpperLeft);

        // ---- data
        Section(settingsBody, "Data");
        RectTransform data = UIKit.Card(settingsBody);
        UIKit.Btn(data, "Add sample data", Theme.SurfaceAlt, () =>
        {
            DataManager.AddSampleData();
            Toast("Sample data added");
            RefreshCurrent();
        }, 100, 36, Theme.Text);
        UIKit.Btn(data, "Delete all data", Theme.Soft(Theme.Red), () =>
        {
            Confirm("Delete all data", "All books, members and loans will be removed. Make a backup first if you may need them.", "Delete all", Theme.Red, () =>
            {
                DataManager.ClearAll();
                Toast("All data deleted");
                RefreshCurrent();
            });
        }, 100, 36, Theme.Red);

        // ---- about
        RectTransform about = UIKit.Card(settingsBody, false);
        UIKit.Label(about, "Library Manager 2.0", 36, Theme.Text, TextAnchor.MiddleLeft, true);
        UIKit.Label(about, "Works offline. Your data stays on this device.", 28, Theme.Sub, TextAnchor.UpperLeft);
        RefreshHeader();
    }

    static string FineName(float f)
    {
        return f <= 0f ? "None" : f.ToString("0.00", CultureInfo.InvariantCulture);
    }

    // a card with a label and an on/off switch
    void Switch(Transform parent, string label, bool on, Action<bool> changed)
    {
        RectTransform card = UIKit.Card(parent);
        Transform row = UIKit.Row(card, 20, TextAnchor.MiddleLeft, false);
        Text t = UIKit.Label(row, label, 38, Theme.Text, TextAnchor.MiddleLeft, true);
        UIKit.Flex(t, 1);

        Image track = UIKit.Box(row, "Switch", on ? Theme.Primary : Theme.Line, 36);
        UIKit.Size(track.rectTransform, 130f, 72f);
        Button b = track.gameObject.AddComponent<Button>();
        b.targetGraphic = track;
        b.transition = Selectable.Transition.None;

        Image knob = UIKit.Box(track.transform, "Knob", Color.white, 0);
        knob.sprite = UIKit.CircleSprite();
        knob.raycastTarget = false;
        RectTransform kr = knob.rectTransform;
        kr.anchorMin = kr.anchorMax = new Vector2(on ? 1f : 0f, 0.5f);
        kr.pivot = new Vector2(on ? 1f : 0f, 0.5f);
        kr.sizeDelta = new Vector2(56f, 56f);
        kr.anchoredPosition = new Vector2(on ? -8f : 8f, 0f);

        b.onClick.AddListener(() => changed(!on));
    }
}
