using Godot;
using MineCad.Rendering;

namespace MineCad.UI.Sidebar;

/// <summary>
/// Sidebar listing all block types grouped by category.
/// Click to select the active block type for placement.
/// </summary>
public partial class BlockPalette : VBoxContainer
{
    private int _selectedBlockId = 1;
    private Button? _selectedButton;

    public override void _Ready()
    {
        var app = AppController.Instance;
        if (app is null) return;

        _selectedBlockId = app.ActiveBlockTypeId;

        // Title
        var title = new Label
        {
            Text = "Blocks",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        title.AddThemeFontSizeOverride("font_size", 14);
        AddChild(title);

        AddChild(new HSeparator());

        // Scroll container for the block list
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        AddChild(scroll);

        var list = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        scroll.AddChild(list);

        foreach (var category in app.BlockRegistry.GetCategories())
        {
            var section = new CollapsibleSection(category);
            PopulateCategory(section, app, category);
            list.AddChild(section);
        }

        // Sync with AppController
        app.ActiveBlockChanged += OnActiveBlockChanged;
    }

    private void PopulateCategory(CollapsibleSection section, AppController app, string category)
    {
        foreach (var blockType in app.BlockRegistry.GetByCategory(category))
        {
            var row = new HBoxContainer();

            // Hatch swatch
            var color = BlueprintTheme.ParseBlockColor(blockType.BlueprintColor);
            var swatch = new HatchSwatch(blockType.HatchPattern, color, 16f);
            row.AddChild(swatch);

            // Spacer
            row.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });

            // Block name button
            var btn = new Button
            {
                Text = blockType.Name,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                Flat = true,
                ToggleMode = true,
                ButtonPressed = blockType.Id == _selectedBlockId
            };

            if (blockType.Id == _selectedBlockId)
                _selectedButton = btn;

            int capturedId = blockType.Id;
            btn.Pressed += () => SelectBlock(capturedId, btn);

            row.AddChild(btn);
            section.Content.AddChild(row);
        }
    }

    private void SelectBlock(int typeId, Button btn)
    {
        var app = AppController.Instance;
        if (app is null) return;

        // Deselect previous
        if (_selectedButton is not null)
            _selectedButton.ButtonPressed = false;

        _selectedBlockId = typeId;
        _selectedButton = btn;
        btn.ButtonPressed = true;

        app.ActiveBlockTypeId = typeId;
    }

    private void OnActiveBlockChanged(int newId)
    {
        _selectedBlockId = newId;
        // Visual highlight will be updated on next click; for external changes
        // we'd need to iterate buttons — acceptable for v1.
    }
}
