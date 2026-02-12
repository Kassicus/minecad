using System;
using System.Collections.Generic;
using MineCad.Core.Data;

namespace MineCad.Core.Commands;

/// <summary>
/// Manages undo/redo stacks for command execution.
/// </summary>
public class CommandHistory
{
    private readonly Stack<ICommand> _undoStack = new();
    private readonly Stack<ICommand> _redoStack = new();
    private readonly VoxelWorld _world;

    public int MaxDepth { get; }
    public int UndoCount => _undoStack.Count;
    public int RedoCount => _redoStack.Count;
    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;

    /// <summary>Fired after any command is executed, undone, or redone.</summary>
    public event Action? HistoryChanged;

    public CommandHistory(VoxelWorld world, int maxDepth = 200)
    {
        _world = world;
        MaxDepth = maxDepth;
    }

    public void Execute(ICommand command)
    {
        command.Execute(_world);
        _undoStack.Push(command);
        _redoStack.Clear();

        // Trim if over max depth
        if (_undoStack.Count > MaxDepth)
            TrimUndoStack();

        HistoryChanged?.Invoke();
    }

    public void Undo()
    {
        if (!CanUndo)
            return;

        var command = _undoStack.Pop();
        command.Undo(_world);
        _redoStack.Push(command);
        HistoryChanged?.Invoke();
    }

    public void Redo()
    {
        if (!CanRedo)
            return;

        var command = _redoStack.Pop();
        command.Execute(_world);
        _undoStack.Push(command);
        HistoryChanged?.Invoke();
    }

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        HistoryChanged?.Invoke();
    }

    public string? PeekUndoDescription()
        => CanUndo ? _undoStack.Peek().Description : null;

    public string? PeekRedoDescription()
        => CanRedo ? _redoStack.Peek().Description : null;

    private void TrimUndoStack()
    {
        // Convert to array, keep most recent MaxDepth items, rebuild
        var items = _undoStack.ToArray();
        _undoStack.Clear();
        // Stack.ToArray() returns top-first, so iterate in reverse to re-push oldest first
        for (int i = Math.Min(items.Length, MaxDepth) - 1; i >= 0; i--)
            _undoStack.Push(items[i]);
    }
}
