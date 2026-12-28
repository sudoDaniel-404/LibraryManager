# 📚 Library Manager

An offline library management app for Android, built with Unity 2022.3 LTS and C#.
Version 2 adds a dashboard, editing, search and filters, renewals, fines, a dark theme and backups.

## ✨ Features

**Dashboard**
- Numbers at a glance: titles, copies in, members, active loans, overdue loans and running fines
- Quick actions, overdue and due-soon lists, most borrowed books

**Books**
- Add, edit and delete books with title, author, category, ISBN and number of copies
- Search by title, author or ISBN; filter by availability and category; sort by name, newest or popularity
- Book details with the full loan history

**Members**
- Add, edit and delete members with phone and email
- Search, details with loan history and running fines

**Loans**
- Lend a book from a book, a member or the + button (book → member)
- Return, and renew a loan (limit and extra days are configurable)
- Overdue loans are highlighted, with a fine per late day
- Filters: active, overdue, returned, all; search by book or member
- Rules: no duplicate loan of the same book to one member, and a loan limit per member

**Settings**
- Loan period, fine per day, renewals and loan limit
- Light and dark theme
- Backup: copy to clipboard, restore from clipboard, save a JSON file on the device
- Load sample data, delete all data

**App**
- Rounded modern design built entirely from code (no assets), page fades, pop-up windows and toasts
- Android back button support, safe-area support for notches
- Safe saving: data is written to a temporary file first, so a crash cannot damage the library
- Data from version 1 loads and upgrades automatically

## 🛠 Tech Stack

- Unity 2022.3.62f1 (LTS)
- C# and uGUI
- JSON storage via `JsonUtility`
- Android (API 24+, IL2CPP, ARM64), portrait

## 🚀 Getting Started

1. Install **Unity 2022.3.62f1** with the Android Build Support, OpenJDK and Android SDK & NDK modules.
2. In Unity Hub, choose **Add → Add project from disk** and select this folder.
3. Wait for the first import. The scene and Android settings are created automatically (or use **Library → Setup Project**).
4. Open `Assets/Scenes/Main.unity` and press **Play**. On the Home tab, tap **Load sample data** to look around.

## 📦 Build an APK

Use **Library → Build APK**. The file is created at `Builds/LibraryManager.apk`.

## 🗂 Project Structure

```
Assets/
  Editor/    Project setup and APK build menu
  Scripts/
    Models/  Book, Member, Loan, AppSettings
    Data/    LibraryData, DataManager (rules, queries, backup, sample data)
    UI/
      LibraryApp.cs            Layout, navigation, pop-up windows, toasts
      LibraryApp.Home.cs       Dashboard
      LibraryApp.Books.cs      Books, lending pickers
      LibraryApp.Members.cs    Members
      LibraryApp.Loans.cs      Loans
      LibraryApp.Settings.cs   Settings and backup
      UIKit.cs                 Widgets, generated sprites and icons
      Theme.cs                 Light and dark colors
      PressScale.cs            Button press effect
```

## ⚠️ Limitations

- English interface only (Persian/RTL is planned).
- Books have no cover images yet.
- Backups are copied through the clipboard or saved as a file on the device; there is no cloud sync.

## 📄 License

Add a license of your choice before making the repository public.
