using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Builds the whole app from code, so no manual scene wiring is needed.
// It starts automatically when any scene loads (see Boot()).
// The class is split into several files: Home, Books, Members, Loans and Settings pages.
public partial class LibraryApp : MonoBehaviour
{
    const int TabCount = 5;
    static readonly string[] TabNames = { "Home", "Books", "Members", "Loans", "Settings" };
    static readonly UIKit.Ico[] TabIcons = { UIKit.Ico.Home, UIKit.Ico.Books, UIKit.Ico.Members, UIKit.Ico.Loans, UIKit.Ico.Settings };

    int tab;
    GameObject canvasObj;
    GameObject[] pages = new GameObject[TabCount];
    List<Image>[] navIcons = new List<Image>[TabCount];
    Text[] navLabels = new Text[TabCount];
    Image[] navBars = new Image[TabCount];
    Text headerTitle, headerSub;
    GameObject fab;

    // pop-up window
    class Modal
    {
        public GameObject root;
        public Transform top;      // fixed area above the scrolling list (search box)
        public Transform body;     // scrolling content (tall) or plain column (short)
        public Transform footer;   // buttons
    }
    Modal modal;

    GameObject toastObj;
    Text toastText;
    Image toastDot;
    CanvasGroup toastGroup;
    Coroutine toastRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (UnityEngine.Object.FindObjectOfType<LibraryApp>() == null)
            new GameObject("LibraryApp").AddComponent<LibraryApp>();
    }

    void Start()
    {
        Application.targetFrameRate = 60;
        Theme.Apply(DataManager.Settings.darkMode);
        UIKit.Init();
        if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        BuildUI();
        ShowTab(0);
    }

    // Android back button / Escape
    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (modal != null) CloseModal();
        else if (tab != 0) ShowTab(0);
        else Application.Quit();
    }

    // =====================================================================
    //  Layout: header, pages, bottom navigation, floating button
    // =====================================================================
    void BuildUI()
    {
        if (canvasObj != null)
        {
            canvasObj.SetActive(false);
            Destroy(canvasObj);
        }
        modal = null;

        canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        Image bg = UIKit.Box(canvasObj.transform, "Background", Theme.Bg);
        UIKit.Stretch(bg.rectTransform, 0, 0, 0, 0);
        bg.raycastTarget = false;

        // safe area (notches / rounded corners)
        RectTransform root = UIKit.Rect("SafeArea", canvasObj.transform);
        Rect sa = Screen.safeArea;
        root.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
        root.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        const float headerH = 190f, navH = 150f;

        // content pages (created first so the header and navigation draw on top of their edges)
        RectTransform area = UIKit.Rect("Content", root);
        UIKit.Stretch(area, 0, navH, 0, headerH - 10f);
        pages[0] = BuildHomePage(area);
        pages[1] = BuildBooksPage(area);
        pages[2] = BuildMembersPage(area);
        pages[3] = BuildLoansPage(area);
        pages[4] = BuildSettingsPage(area);

        BuildHeader(root, headerH);
        BuildNav(root, navH);
        BuildFab(root, navH);
        BuildToast(root, navH);
    }

    void BuildHeader(Transform root, float headerH)
    {
        // the colored block reaches above the screen so only its lower corners are rounded
        Image header = UIKit.Box(root, "Header", Theme.HeaderColor, 46);
        RectTransform hr = header.rectTransform;
        hr.anchorMin = new Vector2(0, 1);
        hr.anchorMax = new Vector2(1, 1);
        hr.pivot = new Vector2(0.5f, 1);
        hr.sizeDelta = new Vector2(0, headerH + 90f);
        hr.anchoredPosition = new Vector2(0, 90f);
        Shadow sh = header.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.18f);
        sh.effectDistance = new Vector2(0f, -6f);

        RectTransform box = UIKit.Rect("HeaderText", root);
        box.anchorMin = new Vector2(0, 1);
        box.anchorMax = new Vector2(1, 1);
        box.pivot = new Vector2(0.5f, 1);
        box.sizeDelta = new Vector2(-88f, headerH - 20f);
        box.anchoredPosition = new Vector2(0, -10f);

        headerTitle = UIKit.Label(box, "", 58, Theme.OnHeader, TextAnchor.LowerLeft, true);
        headerTitle.rectTransform.anchorMin = new Vector2(0, 0.42f);
        headerTitle.rectTransform.anchorMax = new Vector2(1, 1);
        headerTitle.rectTransform.offsetMin = Vector2.zero;
        headerTitle.rectTransform.offsetMax = Vector2.zero;

        headerSub = UIKit.Label(box, "", 30, Theme.OnHeaderSub, TextAnchor.UpperLeft);
        headerSub.rectTransform.anchorMin = new Vector2(0, 0);
        headerSub.rectTransform.anchorMax = new Vector2(1, 0.42f);
        headerSub.rectTransform.offsetMin = Vector2.zero;
        headerSub.rectTransform.offsetMax = Vector2.zero;
    }

    void BuildNav(Transform root, float navH)
    {
        Image nav = UIKit.Box(root, "Nav", Theme.Surface, 40);
        RectTransform nr = nav.rectTransform;
        nr.anchorMin = new Vector2(0, 0);
        nr.anchorMax = new Vector2(1, 0);
        nr.pivot = new Vector2(0.5f, 0);
        nr.sizeDelta = new Vector2(0, navH + 80f);
        nr.anchoredPosition = new Vector2(0, -80f);
        Shadow sh = nav.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, Theme.Dark ? 0.35f : 0.1f);
        sh.effectDistance = new Vector2(0f, 8f);

        RectTransform items = UIKit.Rect("NavItems", root);
        items.anchorMin = new Vector2(0, 0);
        items.anchorMax = new Vector2(1, 0);
        items.pivot = new Vector2(0.5f, 0);
        items.sizeDelta = new Vector2(0, navH);
        items.anchoredPosition = Vector2.zero;
        HorizontalLayoutGroup h = items.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(10, 10, 0, 0);
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = true;

        for (int i = 0; i < TabCount; i++)
        {
            int index = i;
            Image item = UIKit.Box(items, TabNames[i], new Color(0, 0, 0, 0));
            Button b = item.gameObject.AddComponent<Button>();
            b.targetGraphic = item;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => ShowTab(index));

            // little bar above the active tab
            navBars[i] = UIKit.Box(item.transform, "Bar", Theme.Primary, 6);
            navBars[i].raycastTarget = false;
            RectTransform br = navBars[i].rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 1);
            br.pivot = new Vector2(0.5f, 1);
            br.sizeDelta = new Vector2(70, 8);
            br.anchoredPosition = new Vector2(0, -2);

            RectTransform col = UIKit.Col(item.transform, 4);
            UIKit.Stretch(col, 0, 10, 0, 18);
            col.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            col.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;

            navIcons[i] = new List<Image>();
            RectTransform icon = UIKit.Icon(col, TabIcons[i], Theme.Sub, 58f, navIcons[i]);
            navLabels[i] = UIKit.Label(col, TabNames[i], 26, Theme.Sub, TextAnchor.MiddleCenter, true);
        }
    }

    void BuildFab(Transform root, float navH)
    {
        Image img = UIKit.Box(root, "Fab", Theme.Primary, 0);
        img.sprite = UIKit.CircleSprite();
        RectTransform r = img.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(1, 0);
        r.pivot = new Vector2(1, 0);
        r.sizeDelta = new Vector2(150, 150);
        r.anchoredPosition = new Vector2(-40, navH + 36);
        Shadow sh = img.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.3f);
        sh.effectDistance = new Vector2(0f, -8f);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(OnFab);
        img.gameObject.AddComponent<PressScale>();

        RectTransform icon = UIKit.Icon(img.transform, UIKit.Ico.Plus, Color.white, 70f, null);
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
        icon.anchoredPosition = Vector2.zero;
        fab = img.gameObject;
    }

    void BuildToast(Transform root, float navH)
    {
        RectTransform r = UIKit.Rect("Toast", root);
        r.anchorMin = new Vector2(0.06f, 0);
        r.anchorMax = new Vector2(0.94f, 0);
        r.pivot = new Vector2(0.5f, 0);
        r.sizeDelta = new Vector2(0, 120);
        r.anchoredPosition = new Vector2(0, navH + 200);
        Image bg = r.gameObject.AddComponent<Image>();
        bg.sprite = UIKit.RoundedSprite(30);
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.1f, 0.11f, 0.15f, 0.96f);
        bg.raycastTarget = false;
        toastGroup = r.gameObject.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;
        toastGroup.interactable = false;

        toastDot = UIKit.Box(r, "Dot", Theme.Green, 0);
        toastDot.rectTransform.anchorMin = toastDot.rectTransform.anchorMax = new Vector2(0, 0.5f);
        toastDot.rectTransform.pivot = new Vector2(0, 0.5f);
        toastDot.rectTransform.sizeDelta = new Vector2(14, 14);
        toastDot.rectTransform.anchoredPosition = new Vector2(30, 0);
        toastDot.raycastTarget = false;

        toastText = UIKit.Label(r, "", 34, Color.white, TextAnchor.MiddleLeft, true);
        UIKit.Stretch(toastText.rectTransform, 64, 0, 28, 0);
        toastObj = r.gameObject;
        toastObj.SetActive(false);
    }

    // =====================================================================
    //  Navigation
    // =====================================================================
    void ShowTab(int index)
    {
        tab = index;
        for (int i = 0; i < TabCount; i++)
        {
            bool on = i == index;
            pages[i].SetActive(on);
            Color c = on ? Theme.Primary : Theme.Sub;
            foreach (Image img in navIcons[i]) img.color = c;
            navLabels[i].color = c;
            navBars[i].gameObject.SetActive(on);
        }
        headerTitle.text = index == 0 ? "Library" : TabNames[index];
        fab.SetActive(index == 1 || index == 2 || index == 3);
        RefreshCurrent();
        CanvasGroup cg = pages[index].GetComponent<CanvasGroup>();
        if (cg != null) StartCoroutine(FadeIn(cg));
    }

    // redraws the page that is visible (and the header subtitle)
    void RefreshCurrent()
    {
        switch (tab)
        {
            case 0: RefreshHome(); break;
            case 1: RefreshBooks(); break;
            case 2: RefreshMembers(); break;
            case 3: RefreshLoans(); break;
            case 4: RefreshSettings(); break;
        }
        RefreshHeader();
    }

    void RefreshHeader()
    {
        switch (tab)
        {
            case 0: headerSub.text = DateTime.Now.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture); break;
            case 1: headerSub.text = DataManager.Data.books.Count + " titles  •  " + DataManager.AvailableCopies() + " of " + DataManager.TotalCopies() + " copies in"; break;
            case 2: headerSub.text = DataManager.Data.members.Count + " members"; break;
            case 3: headerSub.text = DataManager.ActiveLoans().Count + " active  •  " + DataManager.OverdueCount() + " overdue"; break;
            default: headerSub.text = "Preferences and backup"; break;
        }
    }

    void OnFab()
    {
        if (tab == 1) BookForm(null);
        else if (tab == 2) MemberForm(null);
        else if (tab == 3) NewLoanFlow();
    }

    // registers a page root (adds a CanvasGroup used for the fade-in)
    GameObject AddPage(RectTransform root)
    {
        root.gameObject.AddComponent<CanvasGroup>();
        root.gameObject.SetActive(false);
        return root.gameObject;
    }

    IEnumerator FadeIn(CanvasGroup cg)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.18f;
            cg.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        cg.alpha = 1f;
    }

    // used by the settings page to switch between the light and dark theme
    public void RebuildUI()
    {
        StartCoroutine(RebuildNextFrame());
    }

    IEnumerator RebuildNextFrame()
    {
        yield return null;
        Theme.Apply(DataManager.Settings.darkMode);
        BuildUI();
        ShowTab(tab);
    }

    // =====================================================================
    //  Pop-up windows
    // =====================================================================
    // tall: a big window with a scrolling body (forms, lists); otherwise a small window that fits its content
    Modal OpenModal(string title, bool tall, bool closeOnOutside = false)
    {
        CloseModal();
        Modal m = new Modal();

        Image overlay = UIKit.Box(canvasObj.transform, "Modal", new Color(0f, 0f, 0f, 0.6f));
        UIKit.Stretch(overlay.rectTransform, 0, 0, 0, 0);
        CanvasGroup cg = overlay.gameObject.AddComponent<CanvasGroup>();
        if (closeOnOutside)
        {
            Button ob = overlay.gameObject.AddComponent<Button>();
            ob.targetGraphic = overlay;
            ob.transition = Selectable.Transition.None;
            ob.onClick.AddListener(CloseModal);
        }
        m.root = overlay.gameObject;

        // keep the window inside the safe area
        RectTransform safe = UIKit.Rect("Safe", overlay.transform);
        Rect sa = Screen.safeArea;
        safe.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
        safe.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        safe.offsetMin = Vector2.zero;
        safe.offsetMax = Vector2.zero;

        Image box = UIKit.Box(safe, "Box", Theme.Surface, 38);
        RectTransform br = box.rectTransform;
        if (tall)
        {
            br.anchorMin = new Vector2(0.04f, 0.05f);
            br.anchorMax = new Vector2(0.96f, 0.95f);
            br.offsetMin = Vector2.zero;
            br.offsetMax = Vector2.zero;
        }
        else
        {
            br.anchorMin = new Vector2(0.05f, 0.5f);
            br.anchorMax = new Vector2(0.95f, 0.5f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.sizeDelta = Vector2.zero;
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
        VerticalLayoutGroup v = box.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(36, 36, 36, 36);
        v.spacing = 22;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        UIKit.Label(box.transform, title, 46, Theme.Text, TextAnchor.MiddleLeft, true);

        if (tall)
        {
            m.top = UIKit.Col(box.transform, 16);
            RectTransform scrollRoot;
            m.body = UIKit.VScroll(box.transform, out scrollRoot, false);
            VerticalLayoutGroup bv = m.body.GetComponent<VerticalLayoutGroup>();
            bv.padding = new RectOffset(0, 0, 4, 16);
            bv.spacing = 18;
            LayoutElement le = scrollRoot.gameObject.AddComponent<LayoutElement>();
            le.flexibleHeight = 1;
            le.minHeight = 300;
        }
        else
        {
            m.top = UIKit.Col(box.transform, 14);
            m.body = m.top;
        }
        m.footer = UIKit.Row(box.transform, 16, TextAnchor.MiddleCenter, true);
        modal = m;
        StartCoroutine(PopIn(cg, br));
        return m;
    }

    IEnumerator PopIn(CanvasGroup cg, RectTransform box)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.16f;
            float e = Mathf.Clamp01(t);
            cg.alpha = e;
            box.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, e);
            yield return null;
        }
        cg.alpha = 1f;
        box.localScale = Vector3.one;
    }

    void CloseModal()
    {
        if (modal == null) return;
        modal.root.SetActive(false);
        Destroy(modal.root);
        modal = null;
    }

    void Confirm(string title, string message, string yes, Color yesColor, Action onYes)
    {
        Modal m = OpenModal(title, false, true);
        UIKit.Label(m.body, message, 36, Theme.Sub, TextAnchor.UpperLeft);
        UIKit.Btn(m.footer, "Cancel", Theme.SurfaceAlt, CloseModal, 100, 36, Theme.Text);
        UIKit.Btn(m.footer, yes, yesColor, () => { CloseModal(); onYes(); }, 100, 36);
    }

    // =====================================================================
    //  Toast
    // =====================================================================
    // kind: 0 = success, 1 = error, 2 = info
    void Toast(string message, int kind = 0)
    {
        toastText.text = message;
        toastDot.color = kind == 0 ? Theme.Green : (kind == 1 ? Theme.Red : Theme.Blue);
        toastObj.SetActive(true);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine());
    }

    // shows the error text if there is one, otherwise the success text
    void Result(string error, string success)
    {
        if (error != null) Toast(error, 1);
        else Toast(success, 0);
    }

    IEnumerator ToastRoutine()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / 0.2f;
            toastGroup.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        yield return new WaitForSecondsRealtime(2.2f);
        t = 1f;
        while (t > 0f)
        {
            t -= Time.unscaledDeltaTime / 0.3f;
            toastGroup.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        toastObj.SetActive(false);
    }

    // =====================================================================
    //  Shared helpers for the pages
    // =====================================================================
    static string Money(float v)
    {
        return "$" + v.ToString("0.00", CultureInfo.InvariantCulture);
    }

    static string Initial(string s)
    {
        return string.IsNullOrEmpty(s) ? "?" : s.Substring(0, 1).ToUpperInvariant();
    }

    void Section(Transform parent, string title)
    {
        UIKit.Label(parent, title, 42, Theme.Text, TextAnchor.MiddleLeft, true);
    }

    void InfoRow(Transform parent, string key, string value)
    {
        Transform row = UIKit.Row(parent, 16, TextAnchor.MiddleLeft, false);
        Text k = UIKit.Label(row, key, 32, Theme.Sub);
        UIKit.Size(k, 220f, -1f);
        Text v = UIKit.Label(row, value, 34, Theme.Text, TextAnchor.MiddleLeft, true);
        UIKit.Flex(v, 1);
    }

    // empty-state message inside a list
    void EmptyState(Transform parent, string title, string hint)
    {
        RectTransform c = UIKit.Col(parent, 8, new RectOffset(0, 0, 50, 50));
        UIKit.Label(c, title, 40, Theme.Sub, TextAnchor.MiddleCenter, true);
        if (!string.IsNullOrEmpty(hint)) UIKit.Label(c, hint, 30, Theme.Sub, TextAnchor.MiddleCenter);
    }

    // a search box that refreshes a list while typing
    InputField SearchBox(Transform parent, string placeholder, Action changed)
    {
        InputField f = UIKit.Field(parent, placeholder);
        f.onValueChanged.AddListener(_ => changed());
        return f;
    }
}
