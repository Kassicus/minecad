using Godot;
using MineCad.Rendering;

namespace MineCad.UI;

/// <summary>
/// Applies the blueprint UI theme to the entire layout and styles panel backgrounds.
/// Attached to the root MainLayout node.
/// </summary>
public partial class MainLayoutController : VBoxContainer
{
    public override void _Ready()
    {
        // Apply blueprint theme to cascade to all children
        Theme = BlueprintTheme.CreateUiTheme();

        // Style panel backgrounds
        var toolbar = GetNodeOrNull<PanelContainer>("Toolbar");
        toolbar?.AddThemeStyleboxOverride("panel",
            BlueprintTheme.CreatePanelStyle(BlueprintTheme.ToolbarBackground, 6f));

        var sidebar = GetNodeOrNull<PanelContainer>("ContentArea/Sidebar");
        sidebar?.AddThemeStyleboxOverride("panel",
            BlueprintTheme.CreatePanelStyle(BlueprintTheme.SidebarBackground, 4f));

        var statusBar = GetNodeOrNull<PanelContainer>("StatusBar");
        statusBar?.AddThemeStyleboxOverride("panel",
            BlueprintTheme.CreatePanelStyle(BlueprintTheme.StatusBarBackground, 4f));
    }
}
