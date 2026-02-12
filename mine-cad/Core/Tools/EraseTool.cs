using System.Collections.Generic;
using MineCad.Core.Commands;
using MineCad.Core.Data;

namespace MineCad.Core.Tools;

/// <summary>
/// Tool for erasing blocks. Left-click removes the block at the cell.
/// Click-and-drag erases along the drag path as a batch command.
/// </summary>
public class EraseTool : ITool
{
    private readonly CommandHistory _history;
    private bool _dragging;
    private readonly List<RemoveBlockCommand> _dragCommands = new();

    public string Name => "Erase";
    public string IconPath => "res://UI/Icons/erase.png";

    public EraseTool(CommandHistory history)
    {
        _history = history;
    }

    public void OnCellPressed(Vector3I cell, ToolButton button)
    {
        if (button != ToolButton.Left)
            return;

        _dragging = true;
        _dragCommands.Clear();

        _dragCommands.Add(new RemoveBlockCommand(cell));
    }

    public void OnCellDragged(Vector3I cell, ToolButton button)
    {
        if (button != ToolButton.Left || !_dragging)
            return;

        _dragCommands.Add(new RemoveBlockCommand(cell));
    }

    public void OnCellReleased(Vector3I cell, ToolButton button)
    {
        if (button != ToolButton.Left || !_dragging)
            return;

        _dragging = false;

        if (_dragCommands.Count == 1)
        {
            _history.Execute(_dragCommands[0]);
        }
        else if (_dragCommands.Count > 1)
        {
            _history.Execute(new BatchCommand(
                _dragCommands.ToArray(),
                $"Erase {_dragCommands.Count} blocks"));
        }

        _dragCommands.Clear();
    }

    public void OnCancel()
    {
        _dragging = false;
        _dragCommands.Clear();
    }
}
