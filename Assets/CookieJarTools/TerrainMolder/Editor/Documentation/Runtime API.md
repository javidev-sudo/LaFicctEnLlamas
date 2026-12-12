# Runtime API

Terrain Molder can be driven entirely from code, in the editor and in player builds, through the static `TerrainMolderApi` class.

## Setup

The easiest way is the bootstrap component:

1. Add the **CookieJar Tools → Terrain Molder Bootstrap** component to a GameObject in your scene.
2. The compute shader references are found automatically; assign your `SceneTerrainStampData` asset.
3. Leave **Apply Stamps On Start** ticked to rebuild the terrain when the scene starts.

Alternatively call `TerrainMolderApi.Initialize(...)` yourself with the two compute shaders and the stamp data asset before making any other call.

> **Note:** in a player build all terrain changes are in-memory only and reset when the scene reloads. All API calls must be made from the main thread.

## Example

```csharp
using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using UnityEngine;

public class TerrainMolderApiExample : MonoBehaviour
{
	[SerializeField]
	private Texture2D mountainHeightmap;

	[SerializeField]
	private Mesh rockMesh;

	private async void Start()
	{
		// A TerrainMolderBootstrap component in the scene has already called
		// Initialize for us. Without one, call TerrainMolderApi.Initialize first.
		if (!TerrainMolderApi.IsInitialized) return;

		// Add a 2D heightmap stamp
		// Stamps are plain objects: set fields freely, nothing touches the
		// terrain until an apply call commits the changes.
		var mountain = TerrainMolderApi.AddTextureStamp(mountainHeightmap);
		mountain.Name = "Big Mountain";
		mountain.Position = new Vector3(500, 30, 500); // Y is relative to the terrain's Y position
		mountain.Scale = new Vector3(1, 0.5f, 1);      // Scale Y = height as a fraction of the terrain's height range
		mountain.Rotation = new Vector3(0, 45, 0);

		// Add a 3D mesh stamp
		// The mesh is raycast from above: its top surface becomes the heights.
		var rock = TerrainMolderApi.AddMeshStamp(rockMesh);
		rock.Position = new Vector3(650, 0, 480);
		rock.Scale = new Vector3(120, 0.15f, 120);
		rock.Rotation = new Vector3(10, 0, 0);         // mesh stamps can tilt on any axis

		// Add a road along a spline
		var road = TerrainMolderApi.AddSplineStamp();
		road.SplinePoints.Clear();                         // new spline stamps start with three default points
		road.SplinePoints.Add(new Vector3(-200, 0, -200)); // points are relative to the stamp
		road.SplinePoints.Add(new Vector3(0, 5, 0));
		road.SplinePoints.Add(new Vector3(200, 0, 150));
		road.SplineWidth = 12;
		road.SplineFalloff = 20;

		// Commit everything in one pass
		await TerrainMolderApi.ApplyAllStampsAsync();

		// Change a single stamp later
		// ApplyStampAsync only recomputes this stamp; stamps above it in the
		// stack are re-applied cheaply from their cached contributions.
		mountain.Position += new Vector3(100, 0, 0);
		await TerrainMolderApi.ApplyStampAsync(mountain);

		// Look up, disable and remove stamps
		var found = TerrainMolderApi.GetStamp("Big Mountain");
		found.Enabled = false;                          // keep it, but skip it when applying
		TerrainMolderApi.RemoveStamp(road);             // removals need a full re-apply
		await TerrainMolderApi.ApplyAllStampsAsync();

		// Track progress from another script
		// while (TerrainMolderApi.IsUpdating) { UseProgress(TerrainMolderApi.Progress); }

		// Back to a flat terrain at the base height
		// TerrainMolderApi.ResetTerrain();
	}
}
```

## API summary

| Member | Purpose |
| --- | --- |
| `Initialize(heightmapShader, splatmapShader, stampData)` | One-time setup (done by the bootstrap component). |
| `IsInitialized` | True once the pipeline is ready. |
| `StampData` / `Stamps` | The loaded asset and its stamps in application order. |
| `AddTextureStamp` / `AddMeshStamp` / `AddSplatmapStamp` / `AddSplineStamp` | Create and register a new stamp of each type. |
| `GetStamp(name)` | First stamp with the given name, or null. |
| `RemoveStamp(stamp)` | Unregisters a stamp; re-apply to see the change. |
| `ApplyStampAsync(stamp)` | Commits changes to one stamp (cheap for the rest of the stack). |
| `ApplyAllStampsAsync()` | Rebuilds every stamp on all active terrains. |
| `ResetTerrain()` | Restores all terrains to their flat base state. |
| `IsUpdating` / `Progress` | Whether an update is running, and how far along (0 to 100). |
| `FindStampableTerrains()` | The active terrains the tool will modify. |
