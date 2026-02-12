using Godot;
using MineCad.Core.Data;

namespace MineCad.Rendering;

/// <summary>
/// Static utility for drawing hatch patterns on any CanvasItem (Node2D or Control).
/// All patterns clip their output to the specified rect bounds.
/// </summary>
public static class HatchPatterns
{
    /// <summary>
    /// Master dispatch — draws the specified hatch pattern into the given rect.
    /// </summary>
    public static void Draw(CanvasItem canvas, HatchPatternId pattern, Rect2 rect,
        Color color, float density, float lineWidth)
    {
        switch (pattern)
        {
            case HatchPatternId.SolidFill:
                DrawSolidFill(canvas, rect, color);
                break;
            case HatchPatternId.DiagonalLines:
                DrawDiagonalLines(canvas, rect, color, density, lineWidth);
                break;
            case HatchPatternId.CrossHatch:
                DrawCrossHatch(canvas, rect, color, density, lineWidth);
                break;
            case HatchPatternId.HorizontalLines:
                DrawHorizontalLines(canvas, rect, color, density, lineWidth);
                break;
            case HatchPatternId.VerticalLines:
                DrawVerticalLines(canvas, rect, color, density, lineWidth);
                break;
            case HatchPatternId.Dots:
                DrawDots(canvas, rect, color, density, lineWidth);
                break;
            case HatchPatternId.DashDot:
                DrawDashDot(canvas, rect, color, density, lineWidth);
                break;
            case HatchPatternId.Clear:
                DrawClear(canvas, rect, color, lineWidth);
                break;
            case HatchPatternId.Organic:
                DrawOrganic(canvas, rect, color, density, lineWidth);
                break;
        }
    }

    /// <summary>
    /// Computes hatch density multiplier for a given zoom level.
    /// Sparser at low zoom, denser at high zoom.
    /// </summary>
    public static float DensityForZoom(float zoom)
    {
        return Mathf.Clamp(1.0f / zoom, 0.5f, 3.0f);
    }

    // ── Pattern Implementations ─────────────────────────────────────

    private static void DrawSolidFill(CanvasItem canvas, Rect2 rect, Color color)
    {
        canvas.DrawRect(rect, color);
    }

    private static void DrawDiagonalLines(CanvasItem canvas, Rect2 rect, Color color,
        float density, float lineWidth)
    {
        float spacing = BlueprintTheme.HatchBaseSpacing * density;
        float w = rect.Size.X;
        float h = rect.Size.Y;
        float span = w + h;

        // Lines from top-left to bottom-right (45°)
        for (float d = -h; d < span; d += spacing)
        {
            float x0 = rect.Position.X + d;
            float y0 = rect.Position.Y;
            float x1 = rect.Position.X + d + h;
            float y1 = rect.Position.Y + h;

            // Clip to rect bounds
            ClipLineToRect(ref x0, ref y0, ref x1, ref y1, rect, out bool visible);
            if (visible)
                canvas.DrawLine(new Vector2(x0, y0), new Vector2(x1, y1), color, lineWidth);
        }
    }

    private static void DrawCrossHatch(CanvasItem canvas, Rect2 rect, Color color,
        float density, float lineWidth)
    {
        float spacing = BlueprintTheme.HatchBaseSpacing * density;
        float w = rect.Size.X;
        float h = rect.Size.Y;
        float span = w + h;

        // Top-left to bottom-right
        for (float d = -h; d < span; d += spacing)
        {
            float x0 = rect.Position.X + d;
            float y0 = rect.Position.Y;
            float x1 = rect.Position.X + d + h;
            float y1 = rect.Position.Y + h;

            ClipLineToRect(ref x0, ref y0, ref x1, ref y1, rect, out bool visible);
            if (visible)
                canvas.DrawLine(new Vector2(x0, y0), new Vector2(x1, y1), color, lineWidth);
        }

        // Top-right to bottom-left
        for (float d = -h; d < span; d += spacing)
        {
            float x0 = rect.Position.X + w - d;
            float y0 = rect.Position.Y;
            float x1 = rect.Position.X + w - d - h;
            float y1 = rect.Position.Y + h;

            ClipLineToRect(ref x0, ref y0, ref x1, ref y1, rect, out bool visible);
            if (visible)
                canvas.DrawLine(new Vector2(x0, y0), new Vector2(x1, y1), color, lineWidth);
        }
    }

    private static void DrawHorizontalLines(CanvasItem canvas, Rect2 rect, Color color,
        float density, float lineWidth)
    {
        float spacing = BlueprintTheme.HatchBaseSpacing * density;
        float left = rect.Position.X;
        float right = rect.Position.X + rect.Size.X;

        for (float y = rect.Position.Y + spacing; y < rect.Position.Y + rect.Size.Y; y += spacing)
        {
            canvas.DrawLine(new Vector2(left, y), new Vector2(right, y), color, lineWidth);
        }
    }

    private static void DrawVerticalLines(CanvasItem canvas, Rect2 rect, Color color,
        float density, float lineWidth)
    {
        float spacing = BlueprintTheme.HatchBaseSpacing * density;
        float top = rect.Position.Y;
        float bottom = rect.Position.Y + rect.Size.Y;

        for (float x = rect.Position.X + spacing; x < rect.Position.X + rect.Size.X; x += spacing)
        {
            canvas.DrawLine(new Vector2(x, top), new Vector2(x, bottom), color, lineWidth);
        }
    }

    private static void DrawDots(CanvasItem canvas, Rect2 rect, Color color,
        float density, float lineWidth)
    {
        float spacing = BlueprintTheme.HatchBaseSpacing * density;
        float radius = lineWidth * 0.6f;
        int row = 0;

        for (float y = rect.Position.Y + spacing * 0.5f; y < rect.Position.Y + rect.Size.Y; y += spacing)
        {
            float offsetX = (row % 2 == 1) ? spacing * 0.5f : 0f;
            for (float x = rect.Position.X + spacing * 0.5f + offsetX; x < rect.Position.X + rect.Size.X; x += spacing)
            {
                canvas.DrawCircle(new Vector2(x, y), radius, color);
            }
            row++;
        }
    }

    private static void DrawDashDot(CanvasItem canvas, Rect2 rect, Color color,
        float density, float lineWidth)
    {
        float spacing = BlueprintTheme.HatchBaseSpacing * density;
        float dashLen = spacing * 1.5f;
        float gapLen = spacing * 0.5f;
        float dotRadius = lineWidth * 0.6f;
        float left = rect.Position.X;
        float right = rect.Position.X + rect.Size.X;

        for (float y = rect.Position.Y + spacing; y < rect.Position.Y + rect.Size.Y; y += spacing)
        {
            float x = left;
            bool isDash = true;
            while (x < right)
            {
                if (isDash)
                {
                    float endX = Mathf.Min(x + dashLen, right);
                    canvas.DrawLine(new Vector2(x, y), new Vector2(endX, y), color, lineWidth);
                    x = endX + gapLen;
                }
                else
                {
                    if (x < right)
                        canvas.DrawCircle(new Vector2(x, y), dotRadius, color);
                    x += gapLen;
                }
                isDash = !isDash;
            }
        }
    }

    private static void DrawClear(CanvasItem canvas, Rect2 rect, Color color, float lineWidth)
    {
        // Single diagonal corner-to-corner line (glass indicator)
        // Wash is handled by the caller (PlanViewport / HatchSwatch)
        canvas.DrawLine(
            rect.Position,
            rect.Position + rect.Size,
            color with { A = color.A * 0.5f }, lineWidth);
    }

    private static void DrawOrganic(CanvasItem canvas, Rect2 rect, Color color,
        float density, float lineWidth)
    {
        float spacing = BlueprintTheme.HatchBaseSpacing * density;
        float strokeLen = spacing * 0.7f;

        for (float y = rect.Position.Y + spacing * 0.5f; y < rect.Position.Y + rect.Size.Y; y += spacing)
        {
            for (float x = rect.Position.X + spacing * 0.5f; x < rect.Position.X + rect.Size.X; x += spacing)
            {
                // Deterministic pseudo-random hash based on position
                int ix = Mathf.FloorToInt(x);
                int iz = Mathf.FloorToInt(y);
                uint hash = (uint)(ix * 73856093 ^ iz * 19349663);

                // Derive angle and offset from hash
                float angle = (hash % 628) / 100f; // 0 to ~6.28
                float offsetX = ((hash >> 8) % 100) / 100f * spacing * 0.3f;
                float offsetY = ((hash >> 16) % 100) / 100f * spacing * 0.3f;

                float cx = x + offsetX;
                float cy = y + offsetY;
                float dx = Mathf.Cos(angle) * strokeLen * 0.5f;
                float dy = Mathf.Sin(angle) * strokeLen * 0.5f;

                float x0 = cx - dx;
                float y0 = cy - dy;
                float x1 = cx + dx;
                float y1 = cy + dy;

                // Clip to rect
                ClipLineToRect(ref x0, ref y0, ref x1, ref y1, rect, out bool visible);
                if (visible)
                    canvas.DrawLine(new Vector2(x0, y0), new Vector2(x1, y1), color, lineWidth);
            }
        }
    }

    // ── Line Clipping (Cohen-Sutherland) ────────────────────────────

    private const int Inside = 0, Left = 1, Right = 2, Bottom = 4, Top = 8;

    private static int ComputeOutCode(float x, float y, Rect2 rect)
    {
        int code = Inside;
        if (x < rect.Position.X) code |= Left;
        else if (x > rect.Position.X + rect.Size.X) code |= Right;
        if (y < rect.Position.Y) code |= Top;
        else if (y > rect.Position.Y + rect.Size.Y) code |= Bottom;
        return code;
    }

    private static void ClipLineToRect(ref float x0, ref float y0, ref float x1, ref float y1,
        Rect2 rect, out bool visible)
    {
        float xmin = rect.Position.X;
        float xmax = rect.Position.X + rect.Size.X;
        float ymin = rect.Position.Y;
        float ymax = rect.Position.Y + rect.Size.Y;

        int outcode0 = ComputeOutCode(x0, y0, rect);
        int outcode1 = ComputeOutCode(x1, y1, rect);

        while (true)
        {
            if ((outcode0 | outcode1) == 0)
            {
                visible = true;
                return;
            }
            if ((outcode0 & outcode1) != 0)
            {
                visible = false;
                return;
            }

            int outcodeOut = outcode0 != 0 ? outcode0 : outcode1;
            float x, y;

            if ((outcodeOut & Bottom) != 0)
            {
                x = x0 + (x1 - x0) * (ymax - y0) / (y1 - y0);
                y = ymax;
            }
            else if ((outcodeOut & Top) != 0)
            {
                x = x0 + (x1 - x0) * (ymin - y0) / (y1 - y0);
                y = ymin;
            }
            else if ((outcodeOut & Right) != 0)
            {
                y = y0 + (y1 - y0) * (xmax - x0) / (x1 - x0);
                x = xmax;
            }
            else // Left
            {
                y = y0 + (y1 - y0) * (xmin - x0) / (x1 - x0);
                x = xmin;
            }

            if (outcodeOut == outcode0)
            {
                x0 = x;
                y0 = y;
                outcode0 = ComputeOutCode(x0, y0, rect);
            }
            else
            {
                x1 = x;
                y1 = y;
                outcode1 = ComputeOutCode(x1, y1, rect);
            }
        }
    }
}
