using Godot;
using MineCad.Core.Tools;

namespace MineCad.UI.Toolbar;

/// <summary>
/// Toolbar buttons for tool selection (Place/Erase) and Undo/Redo.
/// </summary>
public partial class ToolSelector : HBoxContainer
{
    private Button _placeBtn = null!;
    private Button _eraseBtn = null!;
    private Button _undoBtn = null!;
    private Button _redoBtn = null!;

    public override void _Ready()
    {
        // Place tool button
        _placeBtn = new Button { Text = "Place (B)", ToggleMode = true, CustomMinimumSize = new Vector2(80, 0) };
        _placeBtn.Pressed += () => SetTool("Place");
        AddChild(_placeBtn);

        // Erase tool button
        _eraseBtn = new Button { Text = "Erase (E)", ToggleMode = true, CustomMinimumSize = new Vector2(80, 0) };
        _eraseBtn.Pressed += () => SetTool("Erase");
        AddChild(_eraseBtn);

        AddChild(new VSeparator());

        // Undo button
        _undoBtn = new Button { Text = "Undo", CustomMinimumSize = new Vector2(60, 0) };
        _undoBtn.Pressed += OnUndo;
        AddChild(_undoBtn);

        // Redo button
        _redoBtn = new Button { Text = "Redo", CustomMinimumSize = new Vector2(60, 0) };
        _redoBtn.Pressed += OnRedo;
        AddChild(_redoBtn);

        var app = AppController.Instance;
        if (app is not null)
        {
            app.ToolManager.ActiveToolChanged += OnActiveToolChanged;
            app.CommandHistory.HistoryChanged += UpdateUndoRedoState;
        }

        UpdateToolHighlight();
        UpdateUndoRedoState();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("tool_place"))
        {
            SetTool("Place");
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("tool_erase"))
        {
            SetTool("Erase");
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("undo"))
        {
            OnUndo();
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("redo"))
        {
            OnRedo();
            GetViewport().SetInputAsHandled();
        }
    }

    private void SetTool(string name)
    {
        AppController.Instance?.ToolManager.SetActiveTool(name);
    }

    private void OnUndo()
    {
        AppController.Instance?.CommandHistory.Undo();
    }

    private void OnRedo()
    {
        AppController.Instance?.CommandHistory.Redo();
    }

    private void OnActiveToolChanged(ITool? _) => UpdateToolHighlight();

    private void UpdateToolHighlight()
    {
        var activeName = AppController.Instance?.ToolManager.ActiveTool?.Name;
        _placeBtn.ButtonPressed = activeName == "Place";
        _eraseBtn.ButtonPressed = activeName == "Erase";
    }

    private void UpdateUndoRedoState()
    {
        var history = AppController.Instance?.CommandHistory;
        _undoBtn.Disabled = history is null || !history.CanUndo;
        _redoBtn.Disabled = history is null || !history.CanRedo;
    }
}
