using Godot;

namespace MineCad.UI.Sidebar;

/// <summary>
/// UI controls for context level rendering: enable toggle, depth slider, opacity slider.
/// </summary>
public partial class ContextControlPanel : VBoxContainer
{
    private CheckButton? _enableToggle;
    private HSlider? _depthSlider;
    private Label? _depthLabel;
    private HSlider? _opacitySlider;
    private Label? _opacityLabel;

    public override void _Ready()
    {
        var app = AppController.Instance;
        if (app is null) return;

        // Title
        var title = new Label
        {
            Text = "Context Levels",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        title.AddThemeFontSizeOverride("font_size", 14);
        AddChild(title);

        // Enable toggle
        _enableToggle = new CheckButton
        {
            Text = "Show Context",
            ButtonPressed = app.ContextEnabled
        };
        _enableToggle.Toggled += on =>
        {
            if (AppController.Instance is { } a)
                a.ContextEnabled = on;
            UpdateSliderState();
        };
        AddChild(_enableToggle);

        // Depth slider
        _depthLabel = new Label { Text = $"Depth: {app.ContextLevelCount}" };
        _depthLabel.AddThemeFontSizeOverride("font_size", 11);
        AddChild(_depthLabel);

        _depthSlider = new HSlider
        {
            MinValue = 0,
            MaxValue = 5,
            Step = 1,
            Value = app.ContextLevelCount,
            Editable = app.ContextEnabled
        };
        _depthSlider.ValueChanged += v =>
        {
            if (AppController.Instance is { } a)
                a.ContextLevelCount = (int)v;
            if (_depthLabel is not null)
                _depthLabel.Text = $"Depth: {(int)v}";
        };
        AddChild(_depthSlider);

        // Opacity slider
        _opacityLabel = new Label { Text = $"Opacity: {app.ContextOpacity:F1}" };
        _opacityLabel.AddThemeFontSizeOverride("font_size", 11);
        AddChild(_opacityLabel);

        _opacitySlider = new HSlider
        {
            MinValue = 0,
            MaxValue = 1,
            Step = 0.05,
            Value = app.ContextOpacity,
            Editable = app.ContextEnabled
        };
        _opacitySlider.ValueChanged += v =>
        {
            if (AppController.Instance is { } a)
                a.ContextOpacity = (float)v;
            if (_opacityLabel is not null)
                _opacityLabel.Text = $"Opacity: {v:F1}";
        };
        AddChild(_opacitySlider);
    }

    private void UpdateSliderState()
    {
        bool enabled = _enableToggle?.ButtonPressed ?? false;
        if (_depthSlider is not null) _depthSlider.Editable = enabled;
        if (_opacitySlider is not null) _opacitySlider.Editable = enabled;
    }
}
