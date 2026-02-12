using Godot;
using MineCad.Rendering;

namespace MineCad.UI.Sidebar;

/// <summary>
/// Reusable VBoxContainer with a toggle header button for collapsing/expanding content.
/// </summary>
public partial class CollapsibleSection : VBoxContainer
{
    private Button _header = null!;
    private VBoxContainer _content;
    private string _title;
    private bool _expanded = true;

    public VBoxContainer Content => _content;

    public CollapsibleSection() : this("Section") { }

    public CollapsibleSection(string title, bool startExpanded = true)
    {
        _title = title;
        _expanded = startExpanded;

        // Create content container eagerly so callers can add children before _Ready
        _content = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Visible = _expanded
        };
    }

    public override void _Ready()
    {
        _header = new Button
        {
            Text = FormatHeader(),
            Flat = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Alignment = HorizontalAlignment.Left
        };
        _header.AddThemeFontSizeOverride("font_size", 12);
        _header.AddThemeColorOverride("font_color", BlueprintTheme.BlockOutlineColor);
        _header.AddThemeColorOverride("font_hover_color", BlueprintTheme.AccentColor);
        _header.Pressed += ToggleExpanded;
        AddChild(_header);
        AddChild(_content);
    }

    private void ToggleExpanded()
    {
        _expanded = !_expanded;
        _content.Visible = _expanded;
        _header.Text = FormatHeader();
    }

    private string FormatHeader()
    {
        return _expanded ? $"v {_title}" : $"> {_title}";
    }
}
