using Godot;
using MineCad.Core.Tools;

namespace MineCad.UI;

/// <summary>
/// Updates the status bar labels from AppController events.
/// Attach to the StatusBar HBoxContainer.
/// </summary>
public partial class StatusBarController : HBoxContainer
{
    private Label _levelLabel = null!;
    private Label _toolLabel = null!;

    public override void _Ready()
    {
        _levelLabel = GetNode<Label>("LevelLabel");
        _toolLabel = GetNode<Label>("ToolLabel");

        var app = AppController.Instance;
        if (app is null) return;

        app.CurrentLevelChanged += OnLevelChanged;
        app.ToolManager.ActiveToolChanged += OnToolChanged;

        UpdateLevelLabel(app.CurrentLevel);
        UpdateToolLabel(app.ToolManager.ActiveTool);
    }

    private void OnLevelChanged(int level) => UpdateLevelLabel(level);
    private void OnToolChanged(ITool? tool) => UpdateToolLabel(tool);

    private void UpdateLevelLabel(int level)
    {
        string suffix = level == 0 ? " (Ground)" : "";
        _levelLabel.Text = $"Y: {level}{suffix}";
    }

    private void UpdateToolLabel(ITool? tool)
    {
        _toolLabel.Text = $"Tool: {tool?.Name ?? "None"}";
    }
}
