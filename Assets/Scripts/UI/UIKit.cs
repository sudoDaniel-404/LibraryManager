using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Small toolbox that builds uGUI widgets from code: rounded panels, buttons, chips, inputs,
// scroll views and simple icons. All sprites are generated at runtime, so no assets are needed.
public static class UIKit
{
    public static Font Font;

    static readonly Dictionary<int, Sprite> rounded = new Dictionary<int, Sprite>();
    static Sprite circle, ring;

    public enum Ico { Home, Books, Members, Loans, Settings, Plus, Search }

    public static void Init()
    {
        if (Font == null) Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    // ---------------------------------------------------------------- sprites
    static Sprite MakeSprite(int size, float radius, float hole)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color32[] px = new Color32[size * size];
        float lo = radius, hi = size - radius, mid = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float cx = Mathf.Clamp(fx, lo, hi), cy = Mathf.Clamp(fy, lo, hi);
                float d = Mathf.Sqrt((fx - cx) * (fx - cx) + (fy - cy) * (fy - cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                if (hole > 0f)
                {
                    float dc = Mathf.Sqrt((fx - mid) * (fx - mid) + (fy - mid) * (fy - mid));
                    a *= Mathf.Clamp01(dc - hole + 0.5f);
                }
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        Vector4 border = hole > 0f || radius >= size / 2f ? Vector4.zero : new Vector4(radius, radius, radius, radius);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    public static Sprite RoundedSprite(int r) { return Rounded(r); }
    public static Sprite CircleSprite() { return Circle(); }

    static Sprite Rounded(int r)
    {
        Sprite s;
        if (rounded.TryGetValue(r, out s) && s != null) return s;
        s = MakeSprite(r * 2 + 8, r, 0f);
        rounded[r] = s;
        return s;
    }

    static Sprite Circle()
    {
        if (circle == null) circle = MakeSprite(64, 32f, 0f);
        return circle;
    }

    static Sprite Ring()
    {
        if (ring == null) ring = MakeSprite(64, 32f, 22f);
        return ring;
    }

    // ---------------------------------------------------------------- basic rects
    public static RectTransform Rect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    // fill the parent with margins (left, bottom, right, top)
    public static void Stretch(RectTransform r, float left, float bottom, float right, float top)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, bottom);
        r.offsetMax = new Vector2(-right, -top);
    }

    public static Image Box(Transform parent, string name, Color color, int radius = 0)
    {
        RectTransform rt = Rect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (radius > 0)
        {
            img.sprite = Rounded(radius);
            img.type = Image.Type.Sliced;
        }
        return img;
    }

    public static void Flex(Component c, float w, float h = -1f)
    {
        LayoutElement le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        if (w >= 0f) le.flexibleWidth = w;
        if (h >= 0f) le.flexibleHeight = h;
    }

    public static void Size(Component c, float w, float h)
    {
        LayoutElement le = c.GetComponent<LayoutElement>();
        if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
        if (w >= 0f) { le.preferredWidth = w; le.minWidth = w; }
        if (h >= 0f) { le.preferredHeight = h; le.minHeight = h; }
    }

    public static void Spacer(Transform parent, float h)
    {
        RectTransform rt = Rect("Spacer", parent);
        Size(rt, -1f, h);
    }

    public static RectTransform Row(Transform parent, float spacing = 16f, TextAnchor align = TextAnchor.MiddleLeft, bool expand = false)
    {
        RectTransform rt = Rect("Row", parent);
        HorizontalLayoutGroup h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = align;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = expand;
        h.childForceExpandHeight = false;
        return rt;
    }

    public static RectTransform Col(Transform parent, float spacing = 12f, RectOffset pad = null)
    {
        RectTransform rt = Rect("Col", parent);
        VerticalLayoutGroup v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = pad ?? new RectOffset(0, 0, 0, 0);
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return rt;
    }

    public static void Clear(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            GameObject child = t.GetChild(i).gameObject;
            child.SetActive(false);
            UnityEngine.Object.Destroy(child);
        }
    }

    // ---------------------------------------------------------------- text
    public static Text Label(Transform parent, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool bold = false)
    {
        RectTransform rt = Rect("Text", parent);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = s;
        t.fontSize = size;
        t.color = c;
        t.alignment = a;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = true;
        t.raycastTarget = false;
        return t;
    }

    // ---------------------------------------------------------------- cards and badges
    public static RectTransform Card(Transform parent, bool shadow = true)
    {
        Image img = Box(parent, "Card", Theme.Surface, 30);
        if (shadow)
        {
            Shadow sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, Theme.Dark ? 0.3f : 0.08f);
            sh.effectDistance = new Vector2(0f, -5f);
        }
        VerticalLayoutGroup v = img.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(30, 30, 26, 26);
        v.spacing = 14;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return img.rectTransform;
    }

    public static void Badge(Transform parent, string text, Color fg, Color bg, int size = 26)
    {
        Image img = Box(parent, "Badge", bg, 28);
        HorizontalLayoutGroup h = img.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(20, 20, 8, 8);
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        Label(img.transform, text, size, fg, TextAnchor.MiddleCenter, true);
    }

    public static void Avatar(Transform parent, string text, Color c, float size)
    {
        Image img = Box(parent, "Avatar", c, 0);
        img.sprite = Circle();
        img.raycastTarget = false;
        Size(img.rectTransform, size, size);
        Text t = Label(img.transform, text, (int)(size * 0.46f), Color.white, TextAnchor.MiddleCenter, true);
        Stretch(t.rectTransform, 0, 0, 0, 0);
    }

    // a thin progress bar (fraction 0..1)
    public static void Bar(Transform parent, float fraction, Color color, float height = 18f)
    {
        Image bg = Box(parent, "Bar", Theme.SurfaceAlt, 12);
        bg.raycastTarget = false;
        Size(bg.rectTransform, -1f, height);
        Image fill = Box(bg.transform, "Fill", color, 12);
        fill.raycastTarget = false;
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(fraction, 0.04f, 1f), 1f);
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
    }

    // ---------------------------------------------------------------- buttons
    public static Button Btn(Transform parent, string label, Color bg, UnityAction onClick, float height = 100f, int size = 36, Color? fg = null, int radius = 26)
    {
        Image img = Box(parent, label, bg, radius);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.None;
        if (onClick != null) b.onClick.AddListener(onClick);
        img.gameObject.AddComponent<PressScale>();
        Size(img.rectTransform, -1f, height);
        Text t = Label(img.transform, label, size, fg ?? Color.white, TextAnchor.MiddleCenter, true);
        Stretch(t.rectTransform, 10, 0, 10, 0);
        return b;
    }

    public static void Disable(Button b)
    {
        b.interactable = false;
        Image img = b.targetGraphic as Image;
        if (img != null) img.color = new Color(img.color.r, img.color.g, img.color.b, 0.3f);
        Text t = b.GetComponentInChildren<Text>();
        if (t != null) t.color = new Color(t.color.r, t.color.g, t.color.b, 0.5f);
    }

    public static Button Chip(Transform parent, string text, bool selected, UnityAction onClick, int size = 30)
    {
        Image img = Box(parent, text, selected ? Theme.Primary : Theme.SurfaceAlt, 32);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.None;
        if (onClick != null) b.onClick.AddListener(onClick);
        img.gameObject.AddComponent<PressScale>();
        HorizontalLayoutGroup h = img.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(30, 30, 16, 16);
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        Label(img.transform, text, size, selected ? Color.white : Theme.Text, TextAnchor.MiddleCenter, true);
        return b;
    }

    static void StyleChip(Button b, bool selected)
    {
        Image img = b.targetGraphic as Image;
        if (img != null) img.color = selected ? Theme.Primary : Theme.SurfaceAlt;
        Text t = b.GetComponentInChildren<Text>();
        if (t != null) t.color = selected ? Color.white : Theme.Text;
    }

    // chips laid out in rows of `cols`; the picked one is highlighted and onPick is called
    public static void ChipGrid(Transform parent, IList<string> names, int cols, string selected, Action<string> onPick, int size = 30)
    {
        List<KeyValuePair<string, Button>> items = new List<KeyValuePair<string, Button>>();
        string current = selected;
        Transform row = null;
        for (int i = 0; i < names.Count; i++)
        {
            if (i % cols == 0) row = Row(parent, 12, TextAnchor.MiddleLeft, true);
            string n = names[i];
            Button b = Chip(row, n, n == current, null, size);
            LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 0f;
            le.flexibleWidth = 1f;
            items.Add(new KeyValuePair<string, Button>(n, b));
            b.onClick.AddListener(() =>
            {
                current = n;
                foreach (KeyValuePair<string, Button> kv in items) StyleChip(kv.Value, kv.Key == current);
                if (onPick != null) onPick(n);
            });
        }
        int rest = names.Count % cols;
        if (rest != 0)
        {
            for (int k = rest; k < cols; k++)
            {
                RectTransform sp = Rect("Fill", row);
                LayoutElement le = sp.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 0f;
                le.flexibleWidth = 1f;
            }
        }
    }

    // ---------------------------------------------------------------- input
    public static InputField Field(Transform parent, string placeholder, InputField.ContentType type = InputField.ContentType.Standard,
                                   TouchScreenKeyboardType keyboard = TouchScreenKeyboardType.Default)
    {
        Image img = Box(parent, "Input", Theme.SurfaceAlt, 24);
        InputField field = img.gameObject.AddComponent<InputField>();
        field.targetGraphic = img;
        Size(img.rectTransform, -1f, 100f);

        Text text = Label(img.transform, "", 36, Theme.Text);
        text.supportRichText = false;
        Stretch(text.rectTransform, 28, 8, 28, 8);
        Text ph = Label(img.transform, placeholder, 36, Theme.Sub);
        ph.fontStyle = FontStyle.Italic;
        Stretch(ph.rectTransform, 28, 8, 28, 8);

        field.textComponent = text;
        field.placeholder = ph;
        field.contentType = type;
        if (keyboard != TouchScreenKeyboardType.Default) field.keyboardType = keyboard;
        return field;
    }

    // ---------------------------------------------------------------- scroll views
    // Vertical scroll view; returns the content transform. With `fill` the view stretches over its parent.
    public static Transform VScroll(Transform parent, out RectTransform scrollRoot, bool fill)
    {
        RectTransform root = Rect("Scroll", parent);
        if (fill) Stretch(root, 0, 0, 0, 0);
        ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();

        RectTransform viewport = Rect("Viewport", root);
        Stretch(viewport, 0, 0, 0, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        Image vpImg = viewport.gameObject.AddComponent<Image>();   // receives drags on empty space
        vpImg.color = new Color(1f, 1f, 1f, 0.004f);

        RectTransform content = Rect("Content", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        VerticalLayoutGroup v = content.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(28, 28, 28, 200);
        v.spacing = 22;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40;

        scrollRoot = root;
        return content;
    }

    // horizontal strip of chips
    public static Transform HScroll(Transform parent, float height)
    {
        RectTransform root = Rect("HScroll", parent);
        Size(root, -1f, height);
        ScrollRect sr = root.gameObject.AddComponent<ScrollRect>();

        RectTransform vp = Rect("Viewport", root);
        Stretch(vp, 0, 0, 0, 0);
        vp.gameObject.AddComponent<RectMask2D>();

        RectTransform content = Rect("Content", vp);
        content.anchorMin = new Vector2(0, 0);
        content.anchorMax = new Vector2(0, 1);
        content.pivot = new Vector2(0, 0.5f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        HorizontalLayoutGroup h = content.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 12;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = true;
        content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = vp;
        sr.content = content;
        sr.horizontal = true;
        sr.vertical = false;
        sr.movementType = ScrollRect.MovementType.Elastic;
        sr.scrollSensitivity = 30;
        return content;
    }

    // ---------------------------------------------------------------- icons
    static Image Part(RectTransform root, Sprite s, float k, float x, float y, float w, float h, Color c, float rot, List<Image> tint)
    {
        RectTransform rt = Rect("p", root);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x * k, y * k);
        rt.sizeDelta = new Vector2(w * k, h * k);
        rt.localRotation = Quaternion.Euler(0f, 0f, rot);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = s;
        img.type = s == circle || s == ring ? Image.Type.Simple : Image.Type.Sliced;
        img.color = c;
        img.raycastTarget = false;
        if (tint != null) tint.Add(img);
        return img;
    }

    // builds a small icon out of rounded shapes; the shapes are added to `tint` so the icon can be recolored
    public static RectTransform Icon(Transform parent, Ico kind, Color c, float size, List<Image> tint)
    {
        RectTransform root = Rect("Icon", parent);
        Size(root, size, size);
        float k = size / 64f;
        Sprite r4 = Rounded(4), r6 = Rounded(6), r13 = Rounded(13), r5 = Rounded(5);
        Sprite ci = Circle(), ri = Ring();
        switch (kind)
        {
            case Ico.Home:
                Part(root, r4, k, 0, 12, 34, 34, c, 45f, tint);
                Part(root, r6, k, 0, -12, 40, 26, c, 0f, tint);
                Part(root, r4, k, 0, -16, 12, 16, Theme.Surface, 0f, null);
                break;
            case Ico.Books:
                Part(root, r6, k, -16, 2, 14, 44, c, 0f, tint);
                Part(root, r6, k, 0, 6, 14, 52, c, 0f, tint);
                Part(root, r6, k, 16, 0, 14, 38, c, 0f, tint);
                Part(root, r4, k, 0, -27, 58, 6, c, 0f, tint);
                break;
            case Ico.Members:
                Part(root, ci, k, 0, 14, 24, 24, c, 0f, tint);
                Part(root, r13, k, 0, -14, 44, 26, c, 0f, tint);
                break;
            case Ico.Loans:
                Part(root, r4, k, -3, 14, 40, 8, c, 0f, tint);
                Part(root, ci, k, 21, 14, 16, 16, c, 0f, tint);
                Part(root, r4, k, 3, -14, 40, 8, c, 0f, tint);
                Part(root, ci, k, -21, -14, 16, 16, c, 0f, tint);
                break;
            case Ico.Settings:
                Part(root, ri, k, 0, 0, 40, 40, c, 0f, tint);
                Part(root, r4, k, 0, 25, 10, 12, c, 0f, tint);
                Part(root, r4, k, 0, -25, 10, 12, c, 0f, tint);
                Part(root, r4, k, 25, 0, 12, 10, c, 0f, tint);
                Part(root, r4, k, -25, 0, 12, 10, c, 0f, tint);
                break;
            case Ico.Plus:
                Part(root, r5, k, 0, 0, 44, 10, c, 0f, tint);
                Part(root, r5, k, 0, 0, 10, 44, c, 0f, tint);
                break;
            case Ico.Search:
                Part(root, ri, k, -6, 6, 38, 38, c, 0f, tint);
                Part(root, r4, k, 16, -16, 24, 8, c, -45f, tint);
                break;
        }
        return root;
    }
}
