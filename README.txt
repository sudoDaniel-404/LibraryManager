Library Manager (Unity 2022.3.62f1, Android)
=============================================

1. Unity Hub -> Add -> Add project from disk -> select the LibraryManager folder.
   (Use Unity 2022.3.62f1 with the Android Build Support module.)
2. Wait for the first import. The project sets itself up automatically
   (creates Assets/Scenes/Main.unity + Android settings).
   If nothing happens: menu  Library > Setup Project.
3. Open Assets/Scenes/Main.unity and press Play.
   (The whole UI is built from code, so there is nothing else to wire up.)
4. Build for phone: menu  Library > Build APK  -> Builds/LibraryManager.apk
   Or: File > Build Settings > Android > Build And Run (USB debugging on).

Features: add/delete books, search, add/delete members, lend (14 days),
return, overdue highlight. Data is stored in library.json under
Application.persistentDataPath.

Note: the UI is in English. Persian text needs a Persian-capable font and
RTL shaping (TextMeshPro + RTL plugin) - can be added as a next step.
