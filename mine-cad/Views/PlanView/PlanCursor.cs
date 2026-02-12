using Godot;
using MineCad.Rendering;

namespace MineCad.Views.PlanView;

/// <summary>
/// Draws a highlight rectangle on the cell under the mouse cursor.
/// </summary>
public partial class PlanCursor : Node2D
{
    private bool _visible;
    private int _cellX;
    private int _cellZ;

    public void UpdateCell(int x, int z)
    {
        if (_cellX == x && _cellZ == z && _visible)
            return;

        _cellX = x;
        _cellZ = z;
        _visible = true;
        QueueRedraw();
    }

    public new void Hide()
    {
        if (!_visible)
            return;
        _visible = false;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!_visible)
            return;

        var pos = new Vector2(
            _cellX * BlueprintTheme.CellSizePx,
            _cellZ * BlueprintTheme.CellSizePx);
        var size = new Vector2(BlueprintTheme.CellSizePx, BlueprintTheme.CellSizePx);

        DrawRect(new Rect2(pos, size), BlueprintTheme.CursorColor);
        DrawRect(new Rect2(pos, size), BlueprintTheme.CursorColor with { A = 0.8f }, false, 1.5f);
    }
}
