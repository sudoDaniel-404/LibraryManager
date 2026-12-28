using UnityEngine;

// Colors for the light and dark look. Call Theme.Apply(dark) before building the UI.
public static class Theme
{
    public static bool Dark;

    public static Color Bg, Surface, SurfaceAlt, Text, Sub, Line, Primary, HeaderColor, OnHeader, OnHeaderSub;

    public static readonly Color Green = new Color32(30, 168, 98, 255);
    public static readonly Color Red = new Color32(226, 68, 64, 255);
    public static readonly Color Orange = new Color32(245, 148, 30, 255);
    public static readonly Color Blue = new Color32(40, 140, 240, 255);

    static readonly Color[] categoryColors =
    {
        new Color32(99, 91, 255, 255),   // indigo
        new Color32(236, 94, 130, 255),  // pink
        new Color32(30, 168, 98, 255),   // green
        new Color32(245, 148, 30, 255),  // orange
        new Color32(40, 140, 240, 255),  // blue
        new Color32(170, 90, 220, 255),  // purple
        new Color32(30, 170, 180, 255)   // teal
    };

    public static void Apply(bool dark)
    {
        Dark = dark;
        if (dark)
        {
            Bg = new Color32(14, 16, 25, 255);
            Surface = new Color32(26, 29, 43, 255);
            SurfaceAlt = new Color32(39, 43, 63, 255);
            Text = new Color32(236, 239, 249, 255);
            Sub = new Color32(150, 157, 178, 255);
            Line = new Color32(48, 53, 74, 255);
            Primary = new Color32(124, 114, 255, 255);
            HeaderColor = new Color32(45, 40, 130, 255);
        }
        else
        {
            Bg = new Color32(242, 244, 250, 255);
            Surface = Color.white;
            SurfaceAlt = new Color32(236, 239, 248, 255);
            Text = new Color32(28, 32, 46, 255);
            Sub = new Color32(108, 116, 136, 255);
            Line = new Color32(224, 228, 238, 255);
            Primary = new Color32(79, 70, 229, 255);
            HeaderColor = new Color32(79, 70, 229, 255);
        }
        OnHeader = Color.white;
        OnHeaderSub = new Color(1f, 1f, 1f, 0.75f);
    }

    // a stable color for every category name
    public static Color CategoryColor(string category)
    {
        int sum = 0;
        if (!string.IsNullOrEmpty(category))
            foreach (char ch in category) sum += ch;
        return categoryColors[sum % categoryColors.Length];
    }

    // the same color as a pale background tint
    public static Color Soft(Color c)
    {
        return new Color(c.r, c.g, c.b, Dark ? 0.22f : 0.14f);
    }
}
