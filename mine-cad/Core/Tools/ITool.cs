using MineCad.Core.Data;

namespace MineCad.Core.Tools;

/// <summary>
/// Strategy interface for input tools (place, erase, select, etc.).
/// Tools receive cell-level input events and produce commands.
/// </summary>
public interface ITool
{
    string Name { get; }
    string IconPath { get; }
    void OnCellPressed(Vector3I cell, ToolButton button);
    void OnCellDragged(Vector3I cell, ToolButton button);
    void OnCellReleased(Vector3I cell, ToolButton button);
    void OnCancel();
}

public enum ToolButton
{
    Left,
    Right,
    Middle
}
