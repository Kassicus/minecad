using System;
using System.Collections.Generic;
using MineCad.Core.Commands;
using MineCad.Core.Data;

namespace MineCad.Core.Tools;

/// <summary>
/// Tool for placing blocks. Left-click places the active block type.
/// Click-and-drag places along the drag path as a batch command.
/// </summary>
public class PlaceTool : ITool
{
    private readonly CommandHistory _history;
    private readonly Func<BlockData> _getActiveBlock;
    private bool _dragging;
    private readonly List<PlaceBlockCommand> _dragCommands = new();

    public string Name => "Place";
    public string IconPath => "res://UI/Icons/place.png";

    /// <param name="history">Command history to execute commands against.</param>
    /// <param name="getActiveBlock">Callback to get the currently selected block type.</param>
    public PlaceTool(CommandHistory history, Func<BlockData> getActiveBlock)
    {
        _history = history;
        _getActiveBlock = getActiveBlock;
    }

    public void OnCellPressed(Vector3I cell, ToolButton button)
    {
        if (button != ToolButton.Left)
            return;

        _dragging = true;
        _dragCommands.Clear();

        var cmd = new PlaceBlockCommand(cell, _getActiveBlock());
        _dragCommands.Add(cmd);
    }

    public void OnCellDragged(Vector3I cell, ToolButton button)
    {
        if (button != ToolButton.Left || !_dragging)
            return;

        var cmd = new PlaceBlockCommand(cell, _getActiveBlock());
        _dragCommands.Add(cmd);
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
                $"Place {_dragCommands.Count} blocks"));
        }

        _dragCommands.Clear();
    }

    public void OnCancel()
    {
        _dragging = false;
        _dragCommands.Clear();
    }
}
