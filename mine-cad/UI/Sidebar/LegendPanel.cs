using System.Collections.Generic;
using System.Linq;
using Godot;
using MineCad.Rendering;
using Vector3I = MineCad.Core.Data.Vector3I;
using BlockData = MineCad.Core.Data.BlockData;

namespace MineCad.UI.Sidebar;

/// <summary>
/// Auto-generated legend showing block types currently in use with swatches and counts.
/// Uses dirty-flag debouncing to avoid per-block rebuilds during drag.
/// </summary>
public partial class LegendPanel : VBoxContainer
{
    private VBoxContainer? _listContainer;
    private bool _dirty = true;

    public override void _Ready()
    {
        var app = AppController.Instance;
        if (app is null) return;

        // Title
        var title = new Label
        {
            Text = "Legend",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        title.AddThemeFontSizeOverride("font_size", 14);
        title.AddThemeColorOverride("font_color", BlueprintTheme.LegendHeaderColor);
        AddChild(title);

        AddChild(new HSeparator());

        // Scrollable list
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new Vector2(0, 80)
        };
        AddChild(scroll);

        _listContainer = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        scroll.AddChild(_listContainer);

        // Subscribe to world events
        app.World.BlockChanged += OnBlockChanged;
        app.World.RegionChanged += OnRegionChanged;
        app.World.WorldCleared += OnWorldCleared;

        _dirty = true;
    }

    public override void _ExitTree()
    {
        var app = AppController.Instance;
        if (app is null) return;

        app.World.BlockChanged -= OnBlockChanged;
        app.World.RegionChanged -= OnRegionChanged;
        app.World.WorldCleared -= OnWorldCleared;
    }

    private void OnBlockChanged(Vector3I pos, BlockData? _) => _dirty = true;
    private void OnRegionChanged(System.Collections.Generic.IReadOnlyList<Vector3I> _) => _dirty = true;
    private void OnWorldCleared() => _dirty = true;

    public override void _Process(double delta)
    {
        if (!_dirty) return;
        _dirty = false;
        RebuildLegend();
    }

    private void RebuildLegend()
    {
        if (_listContainer is null) return;

        // Clear existing children
        foreach (var child in _listContainer.GetChildren())
            child.QueueFree();

        var app = AppController.Instance;
        if (app is null) return;

        // Count blocks by type
        var counts = new Dictionary<int, int>();
        foreach (var (_, block) in app.World.GetAllBlocks())
        {
            counts.TryGetValue(block.TypeId, out int count);
            counts[block.TypeId] = count + 1;
        }

        if (counts.Count == 0)
        {
            var empty = new Label
            {
                Text = "(no blocks placed)",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            empty.AddThemeFontSizeOverride("font_size", 11);
            _listContainer.AddChild(empty);
            return;
        }

        // Sort by count descending
        var sorted = counts.OrderByDescending(kvp => kvp.Value);

        foreach (var (typeId, count) in sorted)
        {
            var blockType = app.BlockRegistry.GetById(typeId);
            if (blockType is null) continue;

            var row = new HBoxContainer();

            // Swatch
            var color = BlueprintTheme.ParseBlockColor(blockType.BlueprintColor);
            var swatch = new HatchSwatch(blockType.HatchPattern, color, BlueprintTheme.LegendSwatchSize);
            row.AddChild(swatch);

            // Spacer
            row.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });

            // Name
            var nameLabel = new Label
            {
                Text = blockType.Name,
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            nameLabel.AddThemeFontSizeOverride("font_size", 11);
            row.AddChild(nameLabel);

            // Count
            var countLabel = new Label
            {
                Text = count.ToString(),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            countLabel.AddThemeFontSizeOverride("font_size", 11);
            countLabel.AddThemeColorOverride("font_color", BlueprintTheme.LegendCountColor);
            row.AddChild(countLabel);

            _listContainer.AddChild(row);
        }
    }
}
