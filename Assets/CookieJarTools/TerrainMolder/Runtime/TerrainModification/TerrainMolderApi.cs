using CookieJarTools.TerrainMolder.Runtime.Gpu;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	/// <summary>
	/// Public entry point for driving Terrain Molder from code, both in the editor
	/// and in player builds.
	///
	/// Either add a <see cref="TerrainMolderBootstrap"/> component to the scene, or
	/// call <see cref="Initialize"/> once with the two compute shaders and the stamp
	/// data asset. After that, mutate stamps freely (they are plain objects) and
	/// commit the changes with <see cref="ApplyStampAsync"/> or
	/// <see cref="ApplyAllStampsAsync"/>.
	///
	/// All calls must be made from the main thread. Terrain modifications made in a
	/// player build are in-memory only and reset when the scene reloads.
	/// </summary>
	public static class TerrainMolderApi
	{
		public static bool IsInitialized { get; private set; }

		/// <summary>The stamp data currently driving the terrain.</summary>
		public static SceneTerrainStampData StampData => TerrainManager.TerrainStampData;

		/// <summary>The stamps in application order (index 0 is applied first).</summary>
		public static IReadOnlyList<TerrainStamp> Stamps =>
			TerrainManager.TerrainStampData != null
				? (IReadOnlyList<TerrainStamp>)TerrainManager.TerrainStampData.Stamps
				: Array.Empty<TerrainStamp>();

		/// <summary>True while a terrain update is running.</summary>
		public static bool IsUpdating => TerrainManager.IsUpdating;

		/// <summary>Progress of the current terrain update, 0-100.</summary>
		public static float Progress => TerrainManager.Progress;

		/// <summary>
		/// Sets up the GPU pipeline and the stamp data. Must be called once before
		/// any other call (the <see cref="TerrainMolderBootstrap"/> component does
		/// this automatically on Awake).
		/// </summary>
		public static void Initialize(
			ComputeShader heightmapComputeShader,
			ComputeShader splatmapComputeShader,
			SceneTerrainStampData stampData)
		{
			if (heightmapComputeShader == null || splatmapComputeShader == null)
			{
				Debug.LogError("TerrainMolderApi.Initialize requires both the heightmap and splatmap compute shaders.");
				return;
			}

			if (stampData == null)
			{
				Debug.LogError("TerrainMolderApi.Initialize requires a SceneTerrainStampData asset.");
				return;
			}

			HeightMapModifier.SetHeightmapComputeShader(heightmapComputeShader);
			SplatmapModifier.SetSplatmapComputeShader(splatmapComputeShader);
			TerrainManager.TerrainStampData = stampData;
			IsInitialized = true;
		}

		/// <summary>Returns the active terrains that can be stamped.</summary>
		public static List<Terrain> FindStampableTerrains() => TerrainManager.FindStampableTerrains();

		/// <summary>Returns the first stamp with the given name, or null.</summary>
		public static TerrainStamp GetStamp(string name)
		{
			foreach (var stamp in Stamps)
			{
				if (stamp.Name == name) return stamp;
			}
			return null;
		}

		/// <summary>Adds a 2D heightmap stamp. Call an apply method to commit.</summary>
		public static TerrainStamp AddTextureStamp(Texture2D stampTexture) => AddStamp(new TerrainStamp(stampTexture));

		/// <summary>Adds a 3D mesh stamp. Call an apply method to commit.</summary>
		public static TerrainStamp AddMeshStamp(Mesh stampMesh) => AddStamp(new TerrainStamp(stampMesh));

		/// <summary>Adds a splatmap-only stamp (size, falloff and texture rules; no heights). Call an apply method to commit.</summary>
		public static TerrainStamp AddSplatmapStamp() => AddStamp(new TerrainStamp(StampType.SplatmapOnly));

		/// <summary>
		/// Adds a spline (road) stamp. Set its SplinePoints, SplineWidth and
		/// SplineFalloff, then call an apply method to commit.
		/// </summary>
		public static TerrainStamp AddSplineStamp() => AddStamp(new TerrainStamp(StampType.Spline));

		/// <summary>Removes a stamp. Call <see cref="ApplyAllStampsAsync"/> to commit.</summary>
		public static bool RemoveStamp(TerrainStamp stamp)
		{
			if (!EnsureReady()) return false;
			return TerrainManager.TerrainStampData.Stamps.Remove(stamp);
		}

		/// <summary>
		/// Applies changes made to the given stamp. Stamps above it in the stack are
		/// re-applied automatically (cheaply, from their cached contributions).
		/// </summary>
		public static async Task ApplyStampAsync(TerrainStamp stamp)
		{
			if (!EnsureReady()) return;

			var index = TerrainManager.TerrainStampData.Stamps.IndexOf(stamp);
			if (index < 0)
			{
				Debug.LogError("TerrainMolderApi.ApplyStampAsync: the stamp is not part of the loaded stamp data.");
				return;
			}

			if (TerrainManager.IsUpdating)
			{
				Debug.LogWarning("TerrainMolderApi.ApplyStampAsync: an update is already running; call ignored.");
				return;
			}

			var previousIndex = TerrainManager.CurrentStampIndex;
			TerrainManager.CurrentStampIndex = index;
			stamp.IsDirty = true;
			await TerrainManager.UpdateTerrainHeights(TerrainManager.FindStampableTerrains());
			TerrainManager.CurrentStampIndex = previousIndex;
		}

		/// <summary>Rebuilds every stamp on all active terrains.</summary>
		public static Task ApplyAllStampsAsync()
		{
			if (!EnsureReady()) return Task.CompletedTask;

			if (TerrainManager.IsUpdating)
			{
				Debug.LogWarning("TerrainMolderApi.ApplyAllStampsAsync: an update is already running; call ignored.");
				return Task.CompletedTask;
			}

			return TerrainManager.UpdateAllStamps(true);
		}

		/// <summary>Resets all active terrains to their flat base state.</summary>
		public static void ResetTerrain()
		{
			if (!EnsureReady()) return;
			TerrainManager.ResetTerrain();
		}

		private static TerrainStamp AddStamp(TerrainStamp stamp)
		{
			if (!EnsureReady()) return null;
			TerrainManager.TerrainStampData.Stamps.Add(stamp);
			return stamp;
		}

		private static bool EnsureReady()
		{
			if (IsInitialized && TerrainManager.TerrainStampData != null) return true;

			// The editor window initializes TerrainManager directly, so treat a
			// loaded stamp data asset as ready even without an explicit Initialize.
			if (TerrainManager.TerrainStampData != null)
			{
				IsInitialized = true;
				return true;
			}

			Debug.LogError("TerrainMolderApi is not initialized. Add a TerrainMolderBootstrap component to the scene or call TerrainMolderApi.Initialize first.");
			return false;
		}
	}
}
