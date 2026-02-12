using MineCad.Core.Data;

namespace MineCad.Core.Project;

/// <summary>
/// Per-project settings such as world bounds.
/// </summary>
public class ProjectSettings
{
    public WorldBounds WorldBounds { get; set; } = WorldBounds.Default;
}
