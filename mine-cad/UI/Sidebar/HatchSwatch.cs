using Godot;
using MineCad.Core.Data;
using MineCad.Rendering;

namespace MineCad.UI.Sidebar;

/// <summary>
/// Custom Control that renders a block's hatch pattern as a small UI swatch.
/// Dark blue background with white/light hatch lines, matching the plan view.
/// </summary>
public partial class HatchSwatch : Control
{
    private HatchPatternId _pattern;
    private Color _color;
    private float _swatchSize;

    public HatchSwatch() { }

    public HatchSwatch(HatchPatternId pattern, Color color, float swatchSize)
    {
        _pattern = pattern;
        _color = color;
        _swatchSize = swatchSize;
        CustomMinimumSize = new Vector2(swatchSize, swatchSize);
    }

    public void Setup(HatchPatternId pattern, Color color, float swatchSize)
    {
        _pattern = pattern;
        _color = color;
        _swatchSize = swatchSize;
        CustomMinimumSize = new Vector2(swatchSize, swatchSize);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, new Vector2(_swatchSize, _swatchSize));

        // Dark blueprint background
        DrawRect(rect, BlueprintTheme.SwatchBackground);

        // Subtle block-color wash
        DrawRect(rect, _color with { A = BlueprintTheme.HatchWashAlpha });

        // White/light hatch lines
        HatchPatterns.Draw(this, _pattern, rect, BlueprintTheme.HatchLineColor,
            1.0f, BlueprintTheme.HatchLineWidthCut);

        // Border
        DrawRect(rect, BlueprintTheme.BlockOutlineColor, false, 1.0f);
    }
}
