using System;

namespace MineCad.Core.Project;

/// <summary>
/// Tracks project metadata: name, file path, dirty flag, timestamps.
/// </summary>
public class ProjectState
{
    public string Name { get; set; } = "Untitled";
    public string? FilePath { get; set; }
    public bool IsDirty { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime ModifiedAt { get; set; } = DateTime.Now;
    public ProjectSettings Settings { get; set; } = new();

    /// <summary>Fired when the dirty flag or project name changes.</summary>
    public event Action? StateChanged;

    public void MarkDirty()
    {
        IsDirty = true;
        ModifiedAt = DateTime.Now;
        StateChanged?.Invoke();
    }

    public void MarkClean()
    {
        IsDirty = false;
        StateChanged?.Invoke();
    }

    public void Reset(string name = "Untitled")
    {
        Name = name;
        FilePath = null;
        IsDirty = false;
        CreatedAt = DateTime.Now;
        ModifiedAt = DateTime.Now;
        Settings = new ProjectSettings();
        StateChanged?.Invoke();
    }

    public string DisplayTitle
        => IsDirty ? $"MinecraftCAD — {Name}*" : $"MinecraftCAD — {Name}";
}
