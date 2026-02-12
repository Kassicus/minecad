using Godot;
using MineCad.Core.Commands;
using MineCad.Core.Data;
using MineCad.Core.Project;
using MineCad.Core.Tools;

namespace MineCad;

/// <summary>
/// Autoload singleton that holds all core state instances.
/// This is the bridge between the pure C# core and Godot.
/// </summary>
public partial class AppController : Node
{
    public static AppController? Instance { get; private set; }

    public VoxelWorld World { get; private set; } = null!;
    public BlockRegistry BlockRegistry { get; private set; } = null!;
    public CommandHistory CommandHistory { get; private set; } = null!;
    public ToolManager ToolManager { get; private set; } = null!;
    public ProjectState ProjectState { get; private set; } = null!;

    /// <summary>Currently active block type ID for placement tools.</summary>
    public int ActiveBlockTypeId { get; set; } = 1;

    /// <summary>Current Y level for the plan view.</summary>
    public int CurrentLevel { get; set; } = 0;

    public override void _Ready()
    {
        Instance = this;

        // Initialize core systems
        World = new VoxelWorld();
        BlockRegistry = new BlockRegistry();
        CommandHistory = new CommandHistory(World);
        ToolManager = new ToolManager();
        ProjectState = new ProjectState();

        // Load default block definitions
        var blocksJson = FileAccess.GetFileAsString("res://Resources/BlockDefinitions/default_blocks.json");
        if (!string.IsNullOrEmpty(blocksJson))
            BlockRegistry.LoadFromJson(blocksJson);

        // Register tools
        var placeTool = new PlaceTool(CommandHistory, () => new BlockData(ActiveBlockTypeId));
        var eraseTool = new EraseTool(CommandHistory);
        ToolManager.Register(placeTool);
        ToolManager.Register(eraseTool);
        ToolManager.SetActiveTool("Place");

        // Wire up dirty flag on edits
        CommandHistory.HistoryChanged += () => ProjectState.MarkDirty();

        GD.Print("AppController initialized — Core systems ready.");
    }
}
