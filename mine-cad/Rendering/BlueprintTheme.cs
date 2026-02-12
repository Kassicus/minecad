using Godot;

namespace MineCad.Rendering;

/// <summary>
/// Read-only constants for the blueprint visual style.
/// Dark blue background with white/light lines — traditional cyanotype aesthetic.
/// Used across all 2D plan/section views and UI chrome.
/// </summary>
public static class BlueprintTheme
{
    // ── Plan view colors ────────────────────────────────────────────
    public static readonly Color BackgroundColor = Color.FromHtml("#1A2744");
    public static readonly Color GridLineColor = Color.FromHtml("#243456");
    public static readonly Color MajorGridLineColor = Color.FromHtml("#2E4268");
    public static readonly Color BlockOutlineColor = Color.FromHtml("#D8E4F0");
    public static readonly Color HatchLineColor = Color.FromHtml("#C8D8E8");
    public static readonly Color TextColor = Color.FromHtml("#E0E8F0");
    public static readonly Color OriginMarkerColor = Color.FromHtml("#FF6B6B");
    public static readonly Color CursorColor = Color.FromHtml("#5A9EE8") with { A = 0.35f };

    // ── Sizes ───────────────────────────────────────────────────────
    public const int CellSizePx = 16;

    // ── Line widths ─────────────────────────────────────────────────
    public const float MinorGridLineWidth = 0.5f;
    public const float MajorGridLineWidth = 1.5f;
    public const float CutPlaneLineWidth = 2.5f;
    public const float ContextLineWidth = 1.0f;
    public const float OriginMarkerWidth = 3.0f;

    // ── Grid ────────────────────────────────────────────────────────
    public const int MajorGridInterval = 10;

    // ── Zoom ────────────────────────────────────────────────────────
    public const float MinZoom = 0.25f;
    public const float MaxZoom = 4.0f;

    // ── Context levels ──────────────────────────────────────────────
    public const int ContextLevelCount = 3;
    public const float ContextOpacityBase = 0.3f;

    // ── Hatch rendering ─────────────────────────────────────────────
    public const float HatchWashAlpha = 0.15f;
    public const float HatchBaseSpacing = 4.0f;
    public const float HatchLineWidthCut = 1.0f;
    public const float HatchLineWidthContext = 0.5f;

    // ── Legend ───────────────────────────────────────────────────────
    public static readonly Color LegendHeaderColor = Color.FromHtml("#D8E4F0");
    public static readonly Color LegendCountColor = Color.FromHtml("#7A90A8");
    public const float LegendSwatchSize = 20f;

    // ── UI chrome ───────────────────────────────────────────────────
    public static readonly Color SidebarBackground = Color.FromHtml("#1E2D42");
    public static readonly Color ToolbarBackground = Color.FromHtml("#162236");
    public static readonly Color StatusBarBackground = Color.FromHtml("#162236");
    public static readonly Color SeparatorColor = Color.FromHtml("#2A3E58");
    public static readonly Color ButtonNormalBg = Color.FromHtml("#253A52");
    public static readonly Color ButtonHoverBg = Color.FromHtml("#2E4A66");
    public static readonly Color ButtonPressedBg = Color.FromHtml("#4A90D9");
    public static readonly Color ButtonPressedText = Colors.White;
    public static readonly Color AccentColor = Color.FromHtml("#4A90D9");
    public static readonly Color SwatchBackground = Color.FromHtml("#1A2744");

    /// <summary>Parse a hex color string (e.g. "#4A90D9") into a Godot Color.</summary>
    public static Color ParseBlockColor(string hex) => Color.FromHtml(hex);

    /// <summary>
    /// Creates a Godot Theme with blueprint styling for UI controls.
    /// Apply to a root Control node to cascade to all children.
    /// </summary>
    public static Theme CreateUiTheme()
    {
        var theme = new Theme();

        // ── Label ───────────────────────────────────────────────────
        theme.SetColor("font_color", "Label", TextColor);

        // ── Button ──────────────────────────────────────────────────
        theme.SetColor("font_color", "Button", TextColor);
        theme.SetColor("font_hover_color", "Button", TextColor);
        theme.SetColor("font_pressed_color", "Button", ButtonPressedText);
        theme.SetColor("font_focus_color", "Button", TextColor);

        var btnNormal = new StyleBoxFlat();
        btnNormal.BgColor = ButtonNormalBg;
        btnNormal.SetCornerRadiusAll(3);
        btnNormal.SetContentMarginAll(4);
        theme.SetStylebox("normal", "Button", btnNormal);

        var btnHover = new StyleBoxFlat();
        btnHover.BgColor = ButtonHoverBg;
        btnHover.SetCornerRadiusAll(3);
        btnHover.SetContentMarginAll(4);
        theme.SetStylebox("hover", "Button", btnHover);

        var btnPressed = new StyleBoxFlat();
        btnPressed.BgColor = ButtonPressedBg;
        btnPressed.SetCornerRadiusAll(3);
        btnPressed.SetContentMarginAll(4);
        theme.SetStylebox("pressed", "Button", btnPressed);

        // ── CheckButton ─────────────────────────────────────────────
        theme.SetColor("font_color", "CheckButton", TextColor);
        theme.SetColor("font_hover_color", "CheckButton", TextColor);
        theme.SetColor("font_pressed_color", "CheckButton", TextColor);

        // ── HSlider ─────────────────────────────────────────────────
        var sliderBg = new StyleBoxFlat();
        sliderBg.BgColor = SeparatorColor;
        sliderBg.SetCornerRadiusAll(2);
        sliderBg.ContentMarginTop = 2;
        sliderBg.ContentMarginBottom = 2;
        theme.SetStylebox("slider", "HSlider", sliderBg);

        var sliderFill = new StyleBoxFlat();
        sliderFill.BgColor = AccentColor;
        sliderFill.SetCornerRadiusAll(2);
        sliderFill.ContentMarginTop = 2;
        sliderFill.ContentMarginBottom = 2;
        theme.SetStylebox("grabber_area", "HSlider", sliderFill);

        // ── HSeparator / VSeparator ─────────────────────────────────
        var sepStyle = new StyleBoxFlat();
        sepStyle.BgColor = SeparatorColor;
        sepStyle.ContentMarginTop = 4;
        sepStyle.ContentMarginBottom = 4;
        theme.SetStylebox("separator", "HSeparator", sepStyle);

        var vsepStyle = new StyleBoxFlat();
        vsepStyle.BgColor = SeparatorColor;
        vsepStyle.ContentMarginLeft = 4;
        vsepStyle.ContentMarginRight = 4;
        theme.SetStylebox("separator", "VSeparator", vsepStyle);

        // ── ScrollContainer ─────────────────────────────────────────
        var scrollBg = new StyleBoxFlat();
        scrollBg.BgColor = Colors.Transparent;
        theme.SetStylebox("panel", "ScrollContainer", scrollBg);

        return theme;
    }

    /// <summary>Creates a StyleBoxFlat for panel backgrounds.</summary>
    public static StyleBoxFlat CreatePanelStyle(Color bgColor, float margin = 4f)
    {
        var style = new StyleBoxFlat();
        style.BgColor = bgColor;
        style.ContentMarginLeft = margin;
        style.ContentMarginTop = margin;
        style.ContentMarginRight = margin;
        style.ContentMarginBottom = margin;
        return style;
    }
}
