namespace MineCad.Core.Data;

/// <summary>
/// Identifies the hatch pattern used to render a block type in blueprint views.
/// Actual drawing logic lives in the Rendering layer.
/// </summary>
public enum HatchPatternId
{
    SolidFill,
    DiagonalLines,
    CrossHatch,
    HorizontalLines,
    VerticalLines,
    Dots,
    DashDot,
    Clear,
    Organic
}
