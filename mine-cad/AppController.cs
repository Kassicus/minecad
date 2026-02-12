using System;
using Godot;
using MineCad.Core.Commands;
using MineCad.Core.Data;
using MineCad.Core.Project;
using MineCad.Core.Tools;
using MineCad.UI.Dialogs;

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

    // ── Active Block ────────────────────────────────────────────────

    private int _activeBlockTypeId = 1;
    /// <summary>Currently active block type ID for placement tools.</summary>
    public int ActiveBlockTypeId
    {
        get => _activeBlockTypeId;
        set
        {
            if (_activeBlockTypeId == value) return;
            _activeBlockTypeId = value;
            ActiveBlockChanged?.Invoke(value);
        }
    }
    public event Action<int>? ActiveBlockChanged;

    // ── Current Level ───────────────────────────────────────────────

    private int _currentLevel;
    /// <summary>Current Y level for the plan view.</summary>
    public int CurrentLevel
    {
        get => _currentLevel;
        set
        {
            if (_currentLevel == value) return;
            _currentLevel = value;
            CurrentLevelChanged?.Invoke(value);
        }
    }
    public event Action<int>? CurrentLevelChanged;

    // ── Context Settings ────────────────────────────────────────────

    private int _contextLevelCount = Rendering.BlueprintTheme.ContextLevelCount;
    public int ContextLevelCount
    {
        get => _contextLevelCount;
        set
        {
            value = Mathf.Clamp(value, 0, 5);
            if (_contextLevelCount == value) return;
            _contextLevelCount = value;
            ContextSettingsChanged?.Invoke();
        }
    }

    private float _contextOpacity = Rendering.BlueprintTheme.ContextOpacityBase;
    public float ContextOpacity
    {
        get => _contextOpacity;
        set
        {
            value = Mathf.Clamp(value, 0f, 1f);
            if (Mathf.IsEqualApprox(_contextOpacity, value)) return;
            _contextOpacity = value;
            ContextSettingsChanged?.Invoke();
        }
    }

    private bool _contextEnabled = true;
    public bool ContextEnabled
    {
        get => _contextEnabled;
        set
        {
            if (_contextEnabled == value) return;
            _contextEnabled = value;
            ContextSettingsChanged?.Invoke();
        }
    }

    public event Action? ContextSettingsChanged;

    // ── File Dialogs ────────────────────────────────────────────────

    private FileDialog? _saveDialog;
    private FileDialog? _openDialog;
    private SaveConfirmDialog? _saveConfirmDialog;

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

        // Update window title on state change
        ProjectState.StateChanged += UpdateWindowTitle;
        UpdateWindowTitle();

        // Create file dialogs
        CreateFileDialogs();

        GD.Print("AppController initialized — Core systems ready.");
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            HandleQuit();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("save"))
        {
            SaveProject();
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("save_as"))
        {
            SaveProjectAs();
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("open"))
        {
            PromptThenLoad();
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("new_project"))
        {
            PromptThenNew();
            GetViewport().SetInputAsHandled();
        }
    }

    // ── Project Management ──────────────────────────────────────────

    public void NewProject()
    {
        World.Clear();
        CommandHistory.Clear();
        ProjectState.Reset();
        CurrentLevel = 0;
        UpdateWindowTitle();
    }

    public void SaveProject()
    {
        if (ProjectState.FilePath is not null)
        {
            WriteProjectFile(ProjectState.FilePath);
        }
        else
        {
            SaveProjectAs();
        }
    }

    public void SaveProjectAs()
    {
        _saveDialog?.PopupCentered(new Vector2I(700, 500));
    }

    public void LoadProject(string path)
    {
        string json;
        try
        {
            json = System.IO.File.ReadAllText(path);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"Failed to read file: {ex.Message}");
            return;
        }

        CommandHistory.Clear();
        if (ProjectSerializer.Deserialize(json, World, ProjectState, BlockRegistry))
        {
            ProjectState.FilePath = path;
            CurrentLevel = 0;
            UpdateWindowTitle();
            GD.Print($"Project loaded: {path}");
        }
        else
        {
            GD.PrintErr("Failed to deserialize project file.");
        }
    }

    // ── Helpers ─────────────────────────────────────────────────────

    private void WriteProjectFile(string path)
    {
        var json = ProjectSerializer.Serialize(World, ProjectState);
        try
        {
            System.IO.File.WriteAllText(path, json);
            ProjectState.FilePath = path;
            ProjectState.MarkClean();
            UpdateWindowTitle();
            GD.Print($"Project saved: {path}");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"Failed to save file: {ex.Message}");
        }
    }

    private void UpdateWindowTitle()
    {
        GetTree().Root.Title = ProjectState.DisplayTitle;
    }

    private void CreateFileDialogs()
    {
        _saveDialog = new FileDialog
        {
            FileMode = FileDialog.FileModeEnum.SaveFile,
            Access = FileDialog.AccessEnum.Filesystem,
            Title = "Save Project As",
            Filters = new[] { $"*{ProjectSerializer.FileExtension} ; MineCad Projects" }
        };
        _saveDialog.FileSelected += path =>
        {
            if (!path.EndsWith(ProjectSerializer.FileExtension))
                path += ProjectSerializer.FileExtension;
            WriteProjectFile(path);
        };
        AddChild(_saveDialog);

        _openDialog = new FileDialog
        {
            FileMode = FileDialog.FileModeEnum.OpenFile,
            Access = FileDialog.AccessEnum.Filesystem,
            Title = "Open Project",
            Filters = new[] { $"*{ProjectSerializer.FileExtension} ; MineCad Projects" }
        };
        _openDialog.FileSelected += LoadProject;
        AddChild(_openDialog);

        _saveConfirmDialog = new SaveConfirmDialog();
        AddChild(_saveConfirmDialog);
    }

    private void PromptIfDirty(Action onProceed)
    {
        if (!ProjectState.IsDirty)
        {
            onProceed();
            return;
        }

        _saveConfirmDialog?.Show(ProjectState.Name, result =>
        {
            switch (result)
            {
                case SaveConfirmDialog.Result.Save:
                    if (ProjectState.FilePath is not null)
                    {
                        WriteProjectFile(ProjectState.FilePath);
                        onProceed();
                    }
                    else
                    {
                        // Save As, then proceed after save
                        _saveDialog!.FileSelected += OnSaveThenProceed;
                        SaveProjectAs();

                        void OnSaveThenProceed(string _)
                        {
                            _saveDialog!.FileSelected -= OnSaveThenProceed;
                            onProceed();
                        }
                    }
                    break;
                case SaveConfirmDialog.Result.DontSave:
                    onProceed();
                    break;
                case SaveConfirmDialog.Result.Cancel:
                    break;
            }
        });
    }

    private void PromptThenNew() => PromptIfDirty(NewProject);

    private void PromptThenLoad() => PromptIfDirty(() =>
        _openDialog?.PopupCentered(new Vector2I(700, 500)));

    private void HandleQuit()
    {
        if (!ProjectState.IsDirty)
        {
            GetTree().Quit();
            return;
        }

        PromptIfDirty(() => GetTree().Quit());
    }
}
