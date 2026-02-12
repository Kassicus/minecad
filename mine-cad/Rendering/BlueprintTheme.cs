using Godot;

namespace MineCad.Rendering;

/// <summary>
/// Read-only constants for the blueprint visual style.
/// Used across all 2D plan/section views.
/// </summary>
public static class BlueprintTheme
{
    // ── Colors ──────────────────────────────────────────────────────
    public static readonly Color BackgroundColor = Color.FromHtml("#E8EDF2");
    public static readonly Color GridLineColor = Color.FromHtml("#B0BEC5");
    public static readonly Color MajorGridLineColor = Color.FromHtml("#90A4AE");
    public static readonly Color BlockOutlineColor = Color.FromHtml("#37474F");
    public static readonly Color TextColor = Color.FromHtml("#263238");
    public static readonly Color OriginMarkerColor = Color.FromHtml("#FF5252");
    public static readonly Color CursorColor = Color.FromHtml("#4A90D9") with { A = 0.35f };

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

    /// <summary>Parse a hex color string (e.g. "#4A90D9") into a Godot Color.</summary>
    public static Color ParseBlockColor(string hex) => Color.FromHtml(hex);
}
