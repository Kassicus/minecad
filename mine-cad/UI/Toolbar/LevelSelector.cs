using Godot;

namespace MineCad.UI.Toolbar;

/// <summary>
/// HBoxContainer with up/down buttons and label for Y-level selection.
/// </summary>
public partial class LevelSelector : HBoxContainer
{
    private Label _levelLabel = null!;

    public override void _Ready()
    {
        // Down button
        var downBtn = new Button { Text = "-", CustomMinimumSize = new Vector2(28, 0) };
        downBtn.Pressed += () => ChangeLevel(-1);
        AddChild(downBtn);

        // Level label
        _levelLabel = new Label
        {
            CustomMinimumSize = new Vector2(100, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        AddChild(_levelLabel);

        // Up button
        var upBtn = new Button { Text = "+", CustomMinimumSize = new Vector2(28, 0) };
        upBtn.Pressed += () => ChangeLevel(1);
        AddChild(upBtn);

        // Ground button
        var groundBtn = new Button { Text = "Ground", CustomMinimumSize = new Vector2(60, 0) };
        groundBtn.Pressed += GoToGround;
        AddChild(groundBtn);

        var app = AppController.Instance;
        if (app is not null)
            app.CurrentLevelChanged += _ => UpdateLabel();

        UpdateLabel();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("level_up"))
        {
            ChangeLevel(1);
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("level_down"))
        {
            ChangeLevel(-1);
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("level_ground"))
        {
            GoToGround();
            GetViewport().SetInputAsHandled();
        }
    }

    private void ChangeLevel(int delta)
    {
        var app = AppController.Instance;
        if (app is null) return;

        int newLevel = app.CurrentLevel + delta;
        var bounds = app.World.Bounds;
        newLevel = Mathf.Clamp(newLevel, bounds.MinY, bounds.MaxY);
        app.CurrentLevel = newLevel;
    }

    private void GoToGround()
    {
        var app = AppController.Instance;
        if (app is not null)
            app.CurrentLevel = 0;
    }

    private void UpdateLabel()
    {
        var app = AppController.Instance;
        if (app is null) return;

        string suffix = app.CurrentLevel == 0 ? " (Ground)" : "";
        _levelLabel.Text = $"Y: {app.CurrentLevel}{suffix}";
    }
}
