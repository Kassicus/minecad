# MinecraftCAD — Phased Development Plan

## Project Overview

MinecraftCAD is a simplified CAD application for planning Minecraft builds with a professional blueprint aesthetic. It provides architectural drawing views (plan, elevation, section, 3D) of a voxel model, allowing users to design builds in a familiar CAD workflow before constructing them in-game.

**Tech Stack:** Godot 4.5.1, .NET / C#
**Target Platforms:** Windows (primary), Linux, macOS
**Max Build Volume:** 256×256×256 blocks (configurable per project)
**Coordinate Convention:** Y-up. Y=0 is ground level. Negative Y is underground. X/Z are horizontal axes.

---

## Architecture Overview

### Core Principles

1. **One Model, Many Views** — A single `VoxelWorld` data model is the source of truth. Plan, elevation, section, and 3D views are all projections/slices of this data. Views never store block data themselves.
2. **Data Layer Has No Godot Dependencies** — `VoxelWorld`, `BlockRegistry`, `BlockData`, and the command system are pure C# classes. They are testable in isolation without Godot.
3. **Observer Pattern for View Sync** — `VoxelWorld` emits C# events on every change. Views subscribe and re-render only affected regions. Views never poll.
4. **Command Pattern for All Edits** — Every mutation to `VoxelWorld` goes through a command object that supports undo/redo. No direct mutation of world data from UI/input code.
5. **Strategy Pattern for Input Tools** — Tool behavior (place, erase, select, line, fill) is encapsulated in swappable strategy objects. The input system delegates to the active tool.

### Namespace / Folder Structure

```
MinecraftCAD/
├── project.godot
├── MinecraftCAD.csproj
├── Core/                          # Pure C# — no Godot dependencies
│   ├── Data/
│   │   ├── VoxelWorld.cs          # Sparse 3D grid, events, queries
│   │   ├── BlockData.cs           # Struct: type ID, orientation, metadata
│   │   ├── BlockRegistry.cs       # Block type definitions, hatch info, colors
│   │   └── BlockType.cs           # Block type definition class
│   ├── Commands/
│   │   ├── ICommand.cs            # Interface: Execute(), Undo(), Description
│   │   ├── CommandHistory.cs      # Undo/redo stack management
│   │   ├── PlaceBlockCommand.cs
│   │   ├── RemoveBlockCommand.cs
│   │   ├── FillRegionCommand.cs
│   │   └── BatchCommand.cs        # Groups multiple commands as one undo step
│   ├── Project/
│   │   ├── ProjectState.cs        # Project metadata, dirty flag, file path
│   │   ├── ProjectSerializer.cs   # Save/load to JSON
│   │   └── ProjectSettings.cs     # Per-project settings (world bounds, etc.)
│   └── Tools/
│       ├── ITool.cs               # Interface: OnClick, OnDrag, OnRelease, Cursor
│       ├── PlaceTool.cs
│       ├── EraseTool.cs
│       ├── SelectTool.cs
│       ├── LineTool.cs
│       ├── RectTool.cs
│       └── FillTool.cs
├── Views/                         # Godot nodes — rendering
│   ├── PlanView/
│   │   ├── PlanViewport.cs        # Node2D: grid + block rendering via _Draw()
│   │   ├── PlanCamera.cs          # Camera2D: pan/zoom controls
│   │   └── PlanCursor.cs          # Visual cursor overlay showing active cell
│   ├── ElevationView/
│   │   ├── ElevationViewport.cs
│   │   └── ElevationCamera.cs
│   ├── SectionView/
│   │   ├── SectionViewport.cs
│   │   └── SectionDefinition.cs
│   └── View3D/
│       ├── VoxelMeshGenerator.cs
│       ├── WorldView3D.cs
│       └── OrbitCamera.cs
├── UI/                            # Godot Control nodes — interface
│   ├── MainLayout.tscn            # Root scene: toolbar, sidebar, viewport area
│   ├── Toolbar/
│   │   ├── ToolSelector.cs
│   │   └── LevelSelector.cs       # Current Y-level control
│   ├── Sidebar/
│   │   ├── BlockPalette.cs        # Block type browser/selector
│   │   └── ProjectPanel.cs        # Project name, save status
│   ├── Dialogs/
│   │   ├── NewProjectDialog.cs
│   │   ├── SaveConfirmDialog.cs
│   │   └── ExportDialog.cs
│   └── ViewTabs.cs                # Tab switching between views
├── Rendering/                     # Shared rendering utilities
│   ├── BlueprintTheme.cs          # Color palette, line weights, constants
│   ├── HatchPatterns.cs           # Hatch pattern definitions and drawing
│   └── GridRenderer.cs            # Shared grid-line drawing logic
├── Resources/                     # Godot resources
│   ├── Themes/
│   │   └── blueprint_default.tres
│   ├── BlockDefinitions/
│   │   └── default_blocks.json    # Shipped block type definitions
│   └── Shaders/                   # For later phases
│       └── hatch_pattern.gdshader
└── Tests/                         # Unit tests for Core/
    ├── VoxelWorldTests.cs
    ├── CommandHistoryTests.cs
    └── BlockRegistryTests.cs
```

### Key Data Structures

```csharp
// BlockData — stored per occupied cell in the world
public readonly struct BlockData
{
    public int TypeId { get; }
    public byte Orientation { get; }  // 0-5 face direction, for later phases
    // Equality, GetHashCode, etc.
}

// VoxelWorld — the single source of truth
public class VoxelWorld
{
    private readonly Dictionary<Vector3I, BlockData> _blocks;

    public event Action<Vector3I, BlockData?>? BlockChanged;    // single block
    public event Action? WorldCleared;                           // bulk reset
    public event Action<IReadOnlyList<Vector3I>>? RegionChanged; // batch update

    public BlockData? GetBlock(Vector3I position);
    public void SetBlock(Vector3I position, BlockData block);    // fires BlockChanged
    public void RemoveBlock(Vector3I position);                  // fires BlockChanged
    public IEnumerable<(Vector3I Pos, BlockData Block)> GetBlocksAtLevel(int y);
    public IEnumerable<(Vector3I Pos, BlockData Block)> GetAllBlocks();
    public Aabb GetBounds();
    // ... query methods for elevation/section projections
}

// ICommand — every edit is a command
public interface ICommand
{
    string Description { get; }
    void Execute(VoxelWorld world);
    void Undo(VoxelWorld world);
}

// ITool — strategy pattern for input handling
public interface ITool
{
    string Name { get; }
    string IconPath { get; }
    void OnCellPressed(Vector3I cell, MouseButton button);
    void OnCellDragged(Vector3I cell, MouseButton button);
    void OnCellReleased(Vector3I cell, MouseButton button);
    void OnCancel();
    CursorShape GetCursor();
}
```

### World Bounds & Conventions

| Property | Value | Notes |
|---|---|---|
| Coordinate system | Y-up, right-handed | Matches Godot's 3D convention |
| Ground level | Y = 0 | Heavy line in elevations, visual separator in plan |
| Default build volume | 128×128×128 | Configurable per project up to 256³ |
| Underground range | Y = -64 minimum | Matches modern Minecraft |
| Above-ground range | Y = 191 maximum | Total 256 levels at max |
| Grid cell size (2D) | 16px at 1x zoom | Tunable constant in BlueprintTheme |
| Block unit | 1 meter / 1 block | 1:1 with Minecraft |

---

## Phase 0 — Project Foundation

**Goal:** Runnable Godot 4.5.1 project with core architecture, data layer, command system, and input framework in place. No rendering yet — purely structural.

### Tasks

- [ ] **0.1 — Project Setup**
  - Create Godot 4.5.1 .NET project
  - Configure .csproj for nullable reference types, C# 12
  - Set up folder/namespace structure per architecture diagram
  - Configure .gitignore for Godot + .NET

- [ ] **0.2 — VoxelWorld Data Layer**
  - Implement `BlockData` struct (TypeId, Orientation)
  - Implement `VoxelWorld` class with sparse `Dictionary<Vector3I, BlockData>`
  - Methods: `SetBlock`, `GetBlock`, `RemoveBlock`, `GetBlocksAtLevel(int y)`, `GetAllBlocks`, `GetBounds`, `Clear`
  - C# events: `BlockChanged`, `WorldCleared`, `RegionChanged`
  - World bounds enforcement (reject out-of-bounds placements)

- [ ] **0.3 — Block Registry**
  - Implement `BlockType` class: Id, Name, Category, HatchPatternId, BlueprintColor
  - Implement `BlockRegistry`: loads block definitions, lookup by ID or name
  - Create initial block definitions JSON with ~15 core blocks:
    - Stone, Cobblestone, Stone Brick, Brick
    - Oak Planks, Spruce Planks, Oak Log
    - Glass, Glass Pane
    - Dirt, Grass Block, Sand, Gravel
    - Iron Block, Diamond Block
  - Define hatch pattern enum/identifiers for each (rendering comes later)

- [ ] **0.4 — Command System**
  - Implement `ICommand` interface
  - Implement `CommandHistory` class (undo/redo stacks, max history depth)
  - Implement `PlaceBlockCommand` and `RemoveBlockCommand`
  - Implement `BatchCommand` (groups multiple commands as single undo step)
  - Verify: execute → undo → redo cycle preserves state correctly

- [ ] **0.5 — Tool Interface**
  - Implement `ITool` interface
  - Implement `ToolManager` class: tracks active tool, delegates input events
  - Stub implementations of `PlaceTool` and `EraseTool` (will connect to UI in Phase 1)

- [ ] **0.6 — Main Scene Scaffold**
  - Create `MainLayout.tscn` with placeholder Control layout:
    - Top toolbar area (HBoxContainer)
    - Left sidebar area (VBoxContainer)
    - Central viewport area (SubViewportContainer or Panel)
    - Bottom status bar (HBoxContainer)
  - Wire up basic scene tree and autoloads if needed
  - Create `AppController.cs` singleton/autoload to hold `VoxelWorld`, `BlockRegistry`, `CommandHistory`, `ToolManager` instances

### Acceptance Criteria

- Project compiles and runs in Godot 4.5.1
- Can programmatically create a VoxelWorld, place blocks, undo, redo, and verify state
- Block registry loads definitions and can look up blocks by ID
- Main scene displays placeholder layout with correct panel structure
- All Core/ classes have zero Godot dependencies (pure C#)

---

## Phase 1 — Plan View & Core Editing Loop

**Goal:** Top-down plan view with grid rendering, block placement/erasure, level switching, and project state management. The user can place blocks, change levels, undo/redo, and save/load. This is the minimum usable product.

### Tasks

- [ ] **1.1 — Blueprint Theme System**
  - Implement `BlueprintTheme` static/singleton class with:
    - Background color (light blue-white, e.g., `#E8EDF2`)
    - Grid line color (light navy, e.g., `#B0BEC5`)
    - Major grid line color (every 10 blocks, slightly darker)
    - Cut-plane line weight (2-3px)
    - Context line weight (1px, dashed)
    - Grid cell size in pixels at 1x zoom (16px default)
  - All rendering code pulls from theme — no hardcoded colors

- [ ] **1.2 — Plan View Grid Rendering**
  - Create `PlanViewport` as a `Node2D` using `_Draw()` override
  - Draw grid lines based on visible area and zoom level
  - Major grid lines every 10 blocks, minor every 1 block
  - Grid line visibility adapts to zoom (hide minor lines when zoomed far out)
  - Origin marker at (0, 0) — crosshairs or distinct marker
  - Ground level indicator if current level is at/near Y=0

- [ ] **1.3 — Plan View Camera**
  - Create `PlanCamera` extending `Camera2D`
  - Pan: middle-mouse drag or right-mouse drag
  - Zoom: scroll wheel, centered on mouse position
  - Zoom limits: 0.25x to 4x (tunable)
  - Smooth zoom interpolation (optional, nice to have)
  - Keyboard pan: arrow keys or WASD

- [ ] **1.4 — Cell Coordinate Mapping**
  - Convert screen/mouse position → grid cell `(x, z)` at current zoom/pan
  - Convert grid cell → screen position for rendering
  - Account for camera offset and zoom
  - This is critical infrastructure — all tools and rendering depend on it

- [ ] **1.5 — Block Rendering (Solid Color v1)**
  - When blocks exist at `CurrentLevel`, render filled rectangles in each occupied cell
  - Color = block type's blueprint color from `BlockRegistry`
  - Outlined with cut-plane line weight
  - Below-cut context: also render blocks at `CurrentLevel - 1` (and optionally -2, -3) with reduced opacity and thinner outlines
  - Call `QueueRedraw()` on `BlockChanged` events from `VoxelWorld`

- [ ] **1.6 — Level Selector**
  - UI control showing current Y level as integer
  - Up/down buttons or spinner to change level
  - Scroll wheel over the selector to change level
  - Keyboard shortcuts: `PageUp` / `PageDown` to change level
  - Display: "Level 3" or "Y: 3", with "Ground" label at Y=0
  - Status bar shows current level at all times

- [ ] **1.7 — Place & Erase Tools Connected**
  - Connect `PlaceTool` to plan view input:
    - Left-click a cell → `PlaceBlockCommand` at `(x, CurrentLevel, z)` with active block type
    - Click-and-drag → place blocks along drag path (each as batch command)
  - Connect `EraseTool`:
    - Left-click → `RemoveBlockCommand`
    - Click-and-drag → erase along drag path
  - Tool switching via toolbar buttons or keyboard shortcuts (e.g., `B` for build/place, `E` for erase)
  - Visual cursor: highlight the cell under the mouse with a distinct outline

- [ ] **1.8 — Block Palette UI**
  - Sidebar panel listing available block types from `BlockRegistry`
  - Each entry shows: name + color swatch (hatch preview comes in Phase 2)
  - Click to select active block type
  - Currently selected block highlighted
  - Search/filter bar at top (stretch goal for this phase)
  - Show active block in toolbar/status bar

- [ ] **1.9 — Undo/Redo UI**
  - `Ctrl+Z` → undo, `Ctrl+Shift+Z` or `Ctrl+Y` → redo
  - Toolbar buttons for undo/redo
  - Buttons disabled when history is empty in that direction
  - Status bar or tooltip shows description of last action

- [ ] **1.10 — Project State Management**
  - Implement `ProjectState` class:
    - Project name (string)
    - File path (null if never saved)
    - Dirty flag (true when unsaved changes exist)
    - World bounds/settings
    - Created/modified timestamps
  - Dirty flag set on every command execution, cleared on save
  - Title bar shows: "MinecraftCAD — [ProjectName]*" (* when dirty)
  - New Project: clears world, resets state, prompts to save if dirty
  - Save: serializes `VoxelWorld` + `ProjectState` to JSON file
  - Save As: save to new file path
  - Load: deserializes from JSON, replaces world state
  - Unsaved changes prompt on: New, Load, Quit

- [ ] **1.11 — Project Serialization**
  - Implement `ProjectSerializer`:
    - Serialize: `VoxelWorld` blocks as array of `{x, y, z, typeId, orientation}`, project metadata, block registry version
    - Deserialize: validate, reconstruct world state
    - File format: `.mcadproj` extension, JSON content (binary optimization can come later)
  - Save/Load file dialogs using Godot's `FileDialog`
  - Handle errors gracefully (corrupt file, missing block types)

- [ ] **1.12 — Keyboard Shortcut Foundation**
  - Define input actions in Godot's Input Map for all shortcuts
  - Shortcuts working in Phase 1:
    - `Ctrl+S` — Save
    - `Ctrl+Shift+S` — Save As
    - `Ctrl+O` — Open/Load
    - `Ctrl+N` — New Project
    - `Ctrl+Z` — Undo
    - `Ctrl+Shift+Z` — Redo
    - `B` — Place tool
    - `E` — Erase tool
    - `PageUp/Down` — Level up/down
    - `Home` — Go to ground level (Y=0)

### Acceptance Criteria

- User can open the app, see a blueprint-styled grid, and pan/zoom around it
- User can select a block type from the palette and click to place blocks on the grid
- Level selector changes the active Y level; placed blocks appear/disappear as level changes
- Below-cut context blocks are visible with reduced visual weight
- Undo/redo works for all placement and erasure
- Projects can be saved to disk, closed, and reloaded with full fidelity
- Dirty flag and unsaved-changes prompts work correctly
- The editing loop feels responsive and coherent

---

## Phase 2 — Blueprint Aesthetic & Visual Polish

**Goal:** Transform the solid-color prototype into a proper blueprint rendering with hatch patterns, line weight hierarchy, and polished visual presentation.

### Tasks

- [ ] **2.1 — Hatch Pattern System**
  - Implement `HatchPatterns` utility class with drawing methods for each pattern type
  - Patterns rendered via `_Draw()` calls (lines, rects, circles within cell bounds):
    - `DiagonalLines` — parallel diagonal lines (stone family)
    - `CrossHatch` — perpendicular diagonal lines (brick, nether brick)
    - `HorizontalLines` — horizontal parallel lines (wood planks)
    - `VerticalLines` — vertical parallel lines (logs, vertical grain)
    - `Dots` — regular dot grid (gravel, sand, aggregate)
    - `DashDot` — dashed lines with dots (mixed materials)
    - `Clear` — empty with border only (glass, air-like)
    - `SolidFill` — solid fill, no pattern (metals, concrete)
    - `Organic` — irregular short curves (dirt, grass, organic)
  - Pattern density scales with zoom level (maintain visual consistency)
  - Each pattern takes: cell rect, color, line weight as parameters

- [ ] **2.2 — Block Type → Hatch Mapping**
  - Update `BlockType` definitions to include hatch pattern ID and pattern parameters
  - Map all ~15 starter blocks to appropriate patterns:
    - Stone → DiagonalLines
    - Cobblestone → Organic
    - Stone Brick → CrossHatch
    - Brick → CrossHatch (different spacing)
    - Oak Planks → HorizontalLines
    - Spruce Planks → HorizontalLines (different spacing)
    - Oak Log → VerticalLines
    - Glass → Clear
    - Dirt → Organic
    - Grass Block → Organic (different density)
    - Sand / Gravel → Dots
    - Iron Block → SolidFill
    - Diamond Block → SolidFill (different color)

- [ ] **2.3 — Plan View Hatch Rendering**
  - Replace solid-color block fills with hatched fills
  - Cut-level blocks: full-opacity hatch with heavy outline
  - Below-cut context blocks: reduced-opacity hatch with thin/dashed outline
  - Hatch lines use the block's blueprint color
  - Cell outline uses a slightly darker shade

- [ ] **2.4 — Line Weight Hierarchy**
  - Implement consistent line weight system across all rendering:
    - **Cut-plane block outlines:** 2.5px (heavy)
    - **Context block outlines:** 1px (light), optionally dashed
    - **Major grid lines (every 10):** 1.5px
    - **Minor grid lines (every 1):** 0.5px
    - **Origin/axis markers:** 3px
    - **Ground plane indicator:** 2px (when viewing underground levels)
  - Line weights scale proportionally with zoom (or clamp to readable range)

- [ ] **2.5 — Blueprint Color Palette / Theme**
  - Implement theme as a resource or static class with named colors:
    - Background: warm white / light blue-gray
    - Grid lines: light blue-gray
    - Text/labels: dark navy
    - Block outlines: navy/dark blue
    - Hatch patterns: per-block-type colors within a constrained palette
  - Optional: "Classic Blueprint" (white on blue) as alternate theme
  - Theme affects all UI chrome as well (toolbar, sidebar backgrounds)

- [ ] **2.6 — Block Palette Visual Update**
  - Update palette entries to show hatch pattern preview swatch alongside name
  - Swatch rendered using same `HatchPatterns` utility
  - Group blocks by category with collapsible sections
  - Search/filter functionality (if not completed in Phase 1)

- [ ] **2.7 — Legend / Key**
  - Auto-generated legend panel (toggleable) showing all block types used in current project
  - Each entry: hatch swatch + block name + count used
  - Positioned as overlay on viewport or as sidebar section
  - Updates as blocks are placed/removed

- [ ] **2.8 — Plan View Context Controls**
  - UI controls for adjusting below-cut context rendering:
    - Number of levels to show below (0, 1, 2, 3)
    - Context opacity slider
    - Toggle context on/off entirely
  - Persist these settings in project state

### Acceptance Criteria

- Plan view blocks render with distinct, readable hatch patterns
- Different block types are immediately visually distinguishable
- Line weights create clear visual hierarchy between cut, context, and grid
- The overall look reads as a "blueprint" — professional, clean, architectural
- Block palette shows hatch previews
- Legend displays all blocks used in the project

---

## Phase 3 — Elevation Views

**Goal:** Four cardinal elevation projections showing the exterior of the build.

### Tasks

- [ ] **3.1 — Elevation Data Query**
  - Add methods to `VoxelWorld` for elevation projection:
    - `GetElevationProjection(Direction dir)` → returns 2D grid of "first visible block" from that direction
    - Direction enum: North (+Z looking -Z), South (-Z looking +Z), East (+X looking -X), West (-X looking +X)
  - For each column in the projection, ray-march from the outside inward and return the first opaque block hit
  - Handle transparent blocks (glass): show them but also show blocks behind at reduced weight

- [ ] **3.2 — Elevation Viewport Rendering**
  - Create `ElevationViewport` as `Node2D` with `_Draw()`
  - Render projected blocks as hatched cells (same hatch system as plan view)
  - Horizontal axis = the horizontal axis perpendicular to view direction
  - Vertical axis = Y (height)
  - Grid lines matching plan view style

- [ ] **3.3 — Ground Line & Level Markers**
  - Draw heavy horizontal line at Y=0 (ground level)
  - Y-axis tick marks showing level numbers
  - Optionally: dashed horizontal lines at every 10th level for reference

- [ ] **3.4 — Elevation Camera**
  - Pan and zoom controls matching plan view behavior
  - Auto-frame: keyboard shortcut to fit the build's bounding box in view

- [ ] **3.5 — View Tab System**
  - Tab bar or button group to switch between views:
    - Plan View
    - North Elevation
    - South Elevation
    - East Elevation
    - West Elevation
  - Active view fills the central viewport area
  - Each view maintains its own camera position/zoom state
  - Later phases add more tabs (3D, sections)

- [ ] **3.6 — Elevation Auto-Update**
  - Elevation views subscribe to `VoxelWorld.BlockChanged` and `RegionChanged`
  - On change: re-project only affected columns (optimization) or full re-render (simpler)
  - Dirty-region tracking if performance requires it

### Acceptance Criteria

- All four elevation views render correctly showing the build's exterior
- Blocks are rendered with hatch patterns matching plan view
- Ground line and level markers are visible and accurate
- Views auto-update when blocks are placed/removed in plan view
- Tab switching is smooth and views maintain their camera state

---

## Phase 4 — 3D View

**Goal:** Interactive 3D visualization for spatial orientation and verification.

### Tasks

- [ ] **4.1 — Voxel Mesh Generation**
  - Implement `VoxelMeshGenerator`:
    - Iterate all blocks in `VoxelWorld`
    - For each block, generate quad faces only where adjacent cells are empty (culled face generation)
    - Output: `ArrayMesh` with vertices, normals, and per-face block type data (via vertex color or UV)
  - Naive approach first (per-block cube with face culling)
  - Greedy meshing optimization: merge adjacent same-type faces into larger quads (performance improvement, implement if needed)

- [ ] **4.2 — Blueprint 3D Material**
  - Create a shader/material that maintains blueprint aesthetic in 3D:
    - Flat coloring per block type (no Minecraft textures)
    - Edge/outline rendering (using normal discontinuity or dedicated edge geometry)
    - Optional: triplanar-projected hatch patterns on block faces
  - Should look like a 3D architectural model, not a Minecraft screenshot

- [ ] **4.3 — 3D Orbit Camera**
  - Implement `OrbitCamera`:
    - Orbit: left-mouse drag rotates around a focal point
    - Pan: middle-mouse drag shifts the focal point
    - Zoom: scroll wheel moves closer/further
    - Auto-frame: keyboard shortcut to frame the build's bounding box
  - Smooth interpolation on all camera movements

- [ ] **4.4 — Slice Plane Visualization**
  - Render the current plan-view Y-level as a translucent horizontal plane in 3D
  - Plane color matches blueprint theme
  - Helps user understand spatial relationship between plan view slice and 3D geometry
  - Toggleable via UI

- [ ] **4.5 — View Coordination (3D ↔ 2D)**
  - Clicking a block in 3D view highlights the corresponding cell in plan view
  - Current level indicator in 3D (horizontal plane) updates when plan view level changes
  - Optional: "go to this level in plan view" action from 3D context

- [ ] **4.6 — 3D Mesh Update Strategy**
  - On single block change: regenerate only the affected chunk (divide world into 16×16×16 chunks for mesh management)
  - On bulk change: regenerate all dirty chunks
  - Background thread mesh generation if needed for responsiveness

- [ ] **4.7 — 3D View Tab Integration**
  - Add "3D" tab to view tab system
  - 3D view uses a `SubViewport` with its own `Camera3D` and scene
  - Maintains camera state when switching tabs

### Acceptance Criteria

- 3D view shows a visually clean, blueprint-styled model of the build
- Orbit/pan/zoom camera feels smooth and intuitive
- Slice plane is visible and tracks the plan view's current level
- Mesh updates responsively when blocks are placed/removed
- Performance is acceptable for builds up to ~50,000 blocks

---

## Phase 5 — Editing Tools & Productivity

**Goal:** A complete set of editing tools that make the app productive for real design work.

### Tasks

- [ ] **5.1 — Selection Tool**
  - Rectangular selection in plan view: click-drag to define region
  - Selected region highlighted with distinct outline (marching ants or themed)
  - Selection is a 2D rect on the current level, but can extend vertically (shift+scroll to grow selection height)
  - Actions on selection: delete, fill with block type, copy, cut
  - `Escape` to deselect

- [ ] **5.2 — Fill Tool**
  - Click on empty cell: flood-fill contiguous empty space at current level (bounded)
  - Click on occupied cell: replace all contiguous same-type blocks
  - Safety limit: max fill count (e.g., 10,000 blocks) with confirmation prompt
  - All filled blocks as single `BatchCommand` for undo

- [ ] **5.3 — Line Tool**
  - Click start point, click end point → fill blocks along line (Bresenham)
  - Preview line while mouse moves between first and second click
  - Hold `Shift` to constrain to horizontal/vertical (axis snap)
  - All placed blocks as single `BatchCommand`

- [ ] **5.4 — Rectangle Tool**
  - Click-drag to define rectangle on current level
  - Mode toggle: filled rectangle or outline only
  - Preview while dragging
  - All placed blocks as single `BatchCommand`

- [ ] **5.5 — Copy/Paste**
  - Copy selected region to clipboard (internal clipboard, not system)
  - Paste: show ghost preview of clipboard contents at cursor, click to place
  - Paste includes Y-offset option (paste at same levels or relative to current level)
  - All pasted blocks as single `BatchCommand`

- [ ] **5.6 — Measurement / Dimension Display**
  - Click two points to show a persistent dimension line with block count
  - Dimension lines rendered in blueprint style (thin lines with ticks and number)
  - Dimensions stored in project and visible in plan view
  - Delete individual dimensions

- [ ] **5.7 — Multi-Level Operations**
  - Selection tool can select a 3D volume (rect on plan + height range)
  - Fill, delete, copy/paste work on 3D volumes
  - Level range selector in toolbar when relevant tools are active

### Acceptance Criteria

- All tools work reliably with undo/redo
- Tools feel intuitive — preview feedback during operations
- Line and rect tools snap to axis when shift is held
- Copy/paste works across levels
- Measurement tool shows accurate block counts
- A user can design a simple house (walls, floor, roof) in under 5 minutes

---

## Phase 6 — Section Views, Block Rotation & Oriented Blocks

**Goal:** Section cut views and support for blocks with orientation (stairs, slabs, logs). These are paired because section views gain the most value when block orientation is visible.

### Tasks

- [ ] **6.1 — Section Cut Definition**
  - In plan view: user activates section tool, clicks two points to define a section line
  - Constrained to cardinal axes initially (vertical line = N-S section, horizontal = E-W section)
  - Section line rendered on plan view with direction arrows and label (S1, S2, etc.)
  - Multiple named sections supported
  - Sections stored in project state

- [ ] **6.2 — Section View Rendering**
  - Create `SectionViewport`:
    - Slice the world along the defined section plane
    - Blocks intersected by the plane: rendered as solid hatched fills with heavy outlines (the "cut" material)
    - Blocks beyond the cut plane (visible behind): rendered with lighter weight, looking into depth
    - Empty space in the cut: blank/background
  - Horizontal axis = along the section line
  - Vertical axis = Y (height)
  - Same hatch pattern system as plan and elevation views

- [ ] **6.3 — Section View Depth**
  - Control how far "into" the section you can see (depth of field)
  - Blocks at increasing depth from the cut plane rendered progressively lighter
  - Depth limit slider (1 block, 5, 10, full depth)

- [ ] **6.4 — Section Tab Integration**
  - Each defined section gets its own tab: "Section S1", "Section S2"
  - Tabs added/removed as sections are created/deleted
  - Section views have their own camera state (pan/zoom)

- [ ] **6.5 — Block Orientation System**
  - Extend `BlockData` to include meaningful orientation:
    - Face direction (6 directions: +X, -X, +Y, -Y, +Z, -Z)
    - Rotation (0°, 90°, 180°, 270° around the face axis)
  - `R` key to rotate active block before placement
  - Orientation preview on cursor

- [ ] **6.6 — Oriented Block Types**
  - Add new block types that use orientation:
    - Stairs (each wood type, stone types) — directional + can be upside-down
    - Slabs (half-blocks) — top or bottom placement
    - Logs — axis-aligned (X, Y, Z)
    - Doors — facing direction
    - Fences / walls — auto-connect to neighbors (visual only)
  - Hatch patterns for these blocks reflect orientation (e.g., stairs show a step profile)

- [ ] **6.7 — Oriented Block Rendering in Views**
  - Plan view: show orientation indicator (arrow, step direction) within the cell
  - Elevation/section views: render the block shape accurately (half-slab fills half the cell, stairs show step profile)
  - 3D view: generate correct mesh geometry for oriented blocks

- [ ] **6.8 — Diagonal Section Cuts (Stretch)**
  - Allow section lines at 45° angles
  - More complex rendering but architecturally useful
  - Defer if implementation is too complex

### Acceptance Criteria

- Users can define section cuts on the plan view and see correct section renderings
- Section views update when blocks change
- Stairs, slabs, and logs can be placed with correct orientation
- Oriented blocks render correctly in all views
- `R` to rotate feels natural and intuitive

---

## Phase 7 — File I/O, Export & Interop

**Goal:** Robust file management and export capabilities, including Minecraft world export.

### Tasks

- [ ] **7.1 — File Format Hardening**
  - Add schema version to project files for forward compatibility
  - Handle missing block types gracefully on load (substitute with placeholder)
  - Compression for large projects (gzip the JSON, or switch to binary format)
  - Auto-save with configurable interval

- [ ] **7.2 — Image Export**
  - Export any view (plan, elevation, section, 3D) to high-resolution PNG
  - Export dialog: resolution selector, include/exclude legend, include/exclude grid
  - Render at export resolution (independent of screen resolution)
  - Title block option: project name, date, scale, view name — standard architectural convention

- [ ] **7.3 — Minecraft Schematic Export (.litematic)**
  - Research and implement `.litematic` file format (used by Litematica mod)
  - Map internal block type IDs to Minecraft block identifiers
  - Export selected region or full project
  - Validate export by documenting how to import into Minecraft

- [ ] **7.4 — Minecraft Schematic Export (.schem)**
  - Implement `.schem` format (used by WorldEdit / FAWE)
  - Same block ID mapping as .litematic
  - Support for both formats gives users flexibility

- [ ] **7.5 — Schematic Import**
  - Import `.litematic` or `.schem` files into MinecraftCAD
  - Map Minecraft block IDs to internal block types (best-effort for unsupported blocks)
  - Place imported schematic at a user-selected position

- [ ] **7.6 — Material Schedule / Bill of Materials**
  - Generate a table showing: block type, hatch swatch, count needed
  - Display as panel in sidebar or as separate dialog
  - Export as CSV or include in image export as table

- [ ] **7.7 — Recent Projects**
  - Track recently opened project file paths
  - Recent projects list on startup or in File menu
  - Pin/unpin favorites

### Acceptance Criteria

- Projects save and load reliably with forward compatibility
- Image exports are high-quality and look professional (suitable for sharing/printing)
- Exported schematics import correctly into Minecraft via Litematica or WorldEdit
- Imported schematics render correctly in MinecraftCAD
- Material schedule is accurate and exportable

---

## Phase 8 — Advanced Features & Polish

**Goal:** Power-user features, UX polish, and community-oriented improvements.

### Tasks

- [ ] **8.1 — Named Stories / Floor Levels**
  - Define named Y-level ranges: "Floor 1" = Y 0-3, "Floor 2" = Y 4-7, etc.
  - Level selector shows story names alongside Y numbers
  - Quick-jump to floor level
  - Per-project story configuration

- [ ] **8.2 — Symmetry / Mirror Tool**
  - Define a symmetry axis on plan view
  - Blocks placed on one side auto-mirror to the other
  - Symmetry modes: X-axis, Z-axis, both (quad symmetry)
  - Toggle on/off easily

- [ ] **8.3 — Layers**
  - Named layers that can be shown/hidden independently
  - Useful for: structural vs decorative, interior vs exterior, electrical (redstone)
  - Layer assignment per block or per operation
  - Layer visibility toggles in sidebar

- [ ] **8.4 — Templates / Prefabs**
  - Save a 3D selection as a named prefab
  - Prefab library panel
  - Place prefabs like stamps (with rotation)
  - Ship some built-in prefabs (standard door frame, window frame, staircase)

- [ ] **8.5 — Additional Block Types**
  - Expand block registry to cover most common Minecraft blocks
  - Community-contributed block definition packs (JSON format)
  - Block definition editor within the app

- [ ] **8.6 — Multi-View Layout**
  - Split the viewport into 2 or 4 views simultaneously (plan + elevation, plan + 3D, etc.)
  - Views stay synchronized
  - Resizable splitters between views

- [ ] **8.7 — Print-Ready Sheet Layouts**
  - Compose multiple views onto a single "sheet" for printing
  - Include title block, legend, scale bar
  - Standard paper sizes (A4, A3, Letter, Tabloid)
  - Export sheet to PDF or high-res PNG

- [ ] **8.8 — Performance Optimization Pass**
  - Profile and optimize rendering for large builds (100,000+ blocks)
  - Consider migrating plan view from `_Draw()` to shader-based rendering if needed
  - Chunk-based dirty tracking for all views
  - LOD for 3D view at distance

### Acceptance Criteria

- Power-user features work without disrupting the core workflow
- Named stories make multi-floor builds easier to navigate
- Symmetry tool correctly mirrors all block types including oriented blocks
- Print-ready sheets look professional and export cleanly
- App performs well with large, complex builds

---

## Cross-Cutting Concerns

These apply across all phases and should be maintained continuously:

### Error Handling
- No silent failures — all errors surface to the user via status bar or dialog
- File I/O operations wrapped in try/catch with user-friendly messages
- Corrupt project files handled gracefully with as much data recovery as possible

### Accessibility
- All tools accessible via keyboard shortcuts
- High-contrast theme option
- Tooltip on every toolbar button and control
- Logical tab order for keyboard navigation

### Performance Targets
- Plan view: 60fps with up to 10,000 visible blocks on screen
- Level switching: < 100ms response time
- Save/load: < 2 seconds for projects up to 100,000 blocks
- 3D view: 30fps minimum with 50,000 visible blocks

### Testing Strategy
- Unit tests for all Core/ classes (VoxelWorld, commands, serialization)
- Manual testing checklist per phase
- Regression testing: each phase includes verification that previous phase features still work
- Save/load round-trip testing with known reference projects

---

## Glossary

| Term | Definition |
|---|---|
| **Cut plane** | The horizontal plane at the current Y level that defines what the plan view shows |
| **Cut-level blocks** | Blocks at the current Y level — rendered with heavy lines and full hatch |
| **Context blocks** | Blocks below the cut plane — rendered lighter to show spatial context |
| **Hatch pattern** | Repeating line/dot pattern filling a block cell to indicate material type |
| **Elevation** | Orthographic projection of the build from one of the four cardinal directions |
| **Section** | A vertical slice through the build, showing interior structure |
| **Story/Floor** | A named Y-level range representing one floor of a build |
| **Sparse storage** | Dictionary-based storage where only occupied cells consume memory |

---

## Revision History

| Date | Change |
|---|---|
| Initial | Created comprehensive phased development plan |
| | Tech stack: Godot 4.5.1 with .NET / C# |
| | Rendering: _Draw() for Phase 1, shader migration evaluated later |
| | Section cuts paired with oriented blocks (Phase 6) |
| | Project state management included in Phase 1 |
