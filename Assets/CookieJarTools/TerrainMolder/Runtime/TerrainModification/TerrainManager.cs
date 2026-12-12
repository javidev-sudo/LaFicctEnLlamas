using CookieJarTools.TerrainMolder.Runtime.Gpu;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	public static partial class TerrainManager
	{
		public const int MAX_CHUNK_SIZE = 512;
		
		internal static int currentStampIndex = -1;
		private static int currentHeightmapResolution;
		private static int currentSplatmapResolution;
		private static CancellationTokenSource source;
		
		public static int CurrentTerrainLayerCount { get; set; }
		
		public static int CurrentStampIndex
		{
			get => currentStampIndex;
			set => currentStampIndex = value;
		}

		public static int CurrentHeightmapResolution
		{
			get => currentHeightmapResolution;
			set => currentHeightmapResolution = value;
		}

		public static CancellationTokenSource Source
		{
			get => source;
			set => source = value;
		}
		
		public static bool IsUpdating { get; set; }
		public static float Progress { get; private set; }
		public static SceneTerrainStampData TerrainStampData { get; set; }

		/// <summary>
		/// Cancels the current terrain modification.
		/// </summary>
		public static void CancelCurrentModification() => Source?.Cancel();
		
		/// <summary>
		/// Disables stamping for the custom window.
		/// </summary>
		public static void DisableStamping() => CurrentStampIndex = -1;

		/// <summary>
		/// Returns true if the terrain will update whenever the scene gui is moved.
		/// </summary>
		/// <returns></returns>
		public static bool LiveModeStampActive() => TerrainStampData.LiveStampUpdates;
		
		/// <summary>
		/// Returns true if the terrain will update whenever the stamp fields are edited.
		/// </summary>
		/// <returns></returns>
		public static bool LiveModeFieldActive() => TerrainStampData.LiveFieldUpdates;
		
		/// <summary>
		/// Toggles whether moving the tools scene gui will update the terrain.
		/// </summary>
		public static void ToggleLiveStampMode()
		{
			if (TerrainStampData != null)
			{
				TerrainStampData.LiveStampUpdates = !TerrainStampData.LiveStampUpdates;
			}
		}
		
		/// <summary>
		/// Toggles whether editing the tools fields will update the terrain.
		/// </summary>
		public static void ToggleLiveFieldMode()
		{
			if (TerrainStampData != null)
			{
				TerrainStampData.LiveFieldUpdates = !TerrainStampData.LiveFieldUpdates;
			}
		}

		/// <summary>
		/// Returns the currently selected stamp for editing.
		/// </summary>
		/// <returns></returns>
		public static TerrainStamp GetCurrentStamp()
		{
			if (CurrentStampIndex >= 0 && CurrentStampIndex < TerrainStampData.Stamps.Count)
			{
				return TerrainStampData.Stamps[CurrentStampIndex];
			}
			return null;
		}

		/// <summary>
		/// Updates all stamps on all active Terrains in the scene.
		/// </summary>
		/// <param name="force"></param>
		public static async Task UpdateAllStamps(bool force = false)
		{
			var lastStampIndex = CurrentStampIndex;
			if (force)
			{
				CurrentStampIndex = 0;
			}

			var terrains = FindStampableTerrains();
			await UpdateTerrainHeights(terrains, force);

			CurrentStampIndex = lastStampIndex;
		}

		/// <summary>
		/// Moves the terrain objects to the configured world Y position, once the
		/// user has opted into the tool managing it. This moves the whole terrain
		/// (unlike BaseHeight, which raises the heightmap's resting level).
		/// </summary>
		private static void ApplyManagedTerrainYPosition(List<Terrain> terrains)
		{
			if (TerrainStampData == null || !TerrainStampData.ManageTerrainYPosition) return;

			foreach (var terrain in terrains)
			{
				var position = terrain.GetPosition();
				if (Mathf.Approximately(position.y, TerrainStampData.TerrainYPosition)) continue;

				position.y = TerrainStampData.TerrainYPosition;
				terrain.transform.position = position;
#if UNITY_EDITOR
				UnityEditor.EditorUtility.SetDirty(terrain.transform);
#endif
			}
		}

		/// <summary>
		/// Returns the active terrains that can be stamped, skipping any without terrain data.
		/// </summary>
		public static List<Terrain> FindStampableTerrains()
		{
			var found = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
			var terrains = new List<Terrain>(found.Length);
			foreach (var terrain in found)
			{
				if (terrain != null && terrain.terrainData != null)
				{
					terrains.Add(terrain);
				}
			}
			return terrains;
		}

		/// <summary>
		/// Will cause all active terrains to be reset to flat with no textures.
		/// </summary>
		public static void ResetTerrain()
		{
			var terrains = FindStampableTerrains();

			foreach (var terrain in terrains)
			{
				if (!Layers.TryGetValue(terrain, out var terrainLayer))
				{
					continue;
				}

				if (terrainLayer.Count > 0)
				{
					terrainLayer[0].SetTerrainLayer(terrain);
					terrain.terrainData.SyncHeightmap();
				}
			}
		}
		
		/// <summary>
		/// Main entry point for updating terrain heights across multiple terrains.
		/// Pass updateSplatmaps false for fast preview updates (e.g. while dragging a
		/// stamp): the splatmap pass is skipped and should be run once afterwards.
		/// </summary>
		public static async Task UpdateTerrainHeights(List<Terrain> terrains, bool force = false, bool updateSplatmaps = true)
		{
			var stampIndex = force ? 0 : CurrentStampIndex;

			if (IsUpdating || stampIndex == -1) return;

			// Callers can hand over stale lists (terrain deleted, terrain data removed),
			// so drop anything that can no longer be stamped.
			terrains = terrains.FindAll(terrain => terrain != null && terrain.terrainData != null);
			if (terrains.Count == 0) return;

			ApplyManagedTerrainYPosition(terrains);

			var stamps = TerrainStampData.Stamps;
			if (stamps.Count <= stampIndex) return;

			var currentStamp = stamps[stampIndex];
			if (!currentStamp.IsDirty && !force) return;
			
			currentStamp.IsDirty = false;
			Progress = 0;
			
			using (var cancellationSource = new CancellationTokenSource())
			{
				Source = cancellationSource;
				IsUpdating = true;

				try
				{
					var terrain1 = terrains[0];
					var terrainDataFirstTerrain = terrain1.terrainData;
					if (terrainDataFirstTerrain == null)
					{
						Debug.LogError($"Terrain {terrain1.name} has no terrain data, Terrain Molder will not be able to modify terrain");
						return;
					}
					
					if (CurrentHeightmapResolution != terrainDataFirstTerrain.heightmapResolution ||
						currentSplatmapResolution != terrainDataFirstTerrain.alphamapResolution ||
						AnyNewTerrains(terrains) ||
						CurrentTerrainLayerCount <= 0)
					{
						InitializeBaseTerrainState(terrains);
					}

					if (updateSplatmaps)
					{
						TerrainStampData.UpdateTerrainLayers(terrains);
					}
					ApplyExistingLayers(terrains);
					
					if (force)
					{
						stampIndex = 0;
					}

					for (var index = stampIndex; index < stamps.Count; index++)
					{
						if (cancellationSource.IsCancellationRequested) break;

						var stamp = stamps[index];
						stamp.IsDirty = false;

						if (!stamp.Enabled)
						{
							// Disabled stamps contribute nothing; make sure their
							// cached layers aren't restored either.
							foreach (var terrain in terrains)
							{
								GetOrCreateLayer(terrain, index).MarkNotVisible();
							}
							continue;
						}

						stamp.CalculateStampPropertiesForTerrains(terrains);

						// Blend values are only consumed by the splatmap pass, so skip
						// computing them for stamps that won't run it. Splat-only stamps
						// always run their splat pass — it is their entire effect — so
						// they stay visible during heightmap-only preview updates too.
						var processSplatmapsForStamp = (updateSplatmaps || stamp.StampType == StampType.SplatmapOnly)
							&& TerrainStampData.TerrainLayerData.HasLayers()
							&& stamp.HasTextureRules();

						var (modifiedTerrains, terrainModifications)
							= await ProcessStampHeightmaps(
							stamp,
							terrains,
							index,
							processSplatmapsForStamp,
							cancellationSource.Token);

						if (processSplatmapsForStamp)
						{
							await ProcessSplatmaps(
								stamp,
								modifiedTerrains,
								terrainModifications,
								index,
								cancellationSource.Token);
						}

						//Dispose of all old Render Textures
						foreach (var terrain in modifiedTerrains)
						{
							var terrainLayer = GetOrCreateLayer(terrain, index);
							terrainLayer.CleanupOldHeightmapTextures();
						}

						foreach (var (_, computeBuffer) in terrainModifications)
						{
							computeBuffer.Release();
							computeBuffer.Dispose();
						}
					}

					// Sync CPU-side terrain data (LODs, collider, alphamaps) once per
					// pass instead of per stamp per terrain.
					foreach (var terrain in terrains)
					{
						var terrainData = terrain.terrainData;
						terrainData.SyncHeightmap();
						if (updateSplatmaps)
						{
							terrainData.SyncTexture(TerrainData.AlphamapTextureName);
#if UNITY_EDITOR
							UnityEditor.EditorUtility.SetDirty(terrain);
#endif
						}
					}

				}
				catch (Exception e)
				{
					Debug.LogException(e);
				}
				finally
				{
					Source = null;
					IsUpdating = false;
				}
			}
		}

		private static async Task<(List<Terrain>, Dictionary<Terrain, ComputeBuffer>)> ProcessStampHeightmaps(
			TerrainStamp stamp,
			List<Terrain> terrains,
			int stampIndex,
			bool blendValuesNeeded,
			CancellationToken ct)
		{
			var modifiedTerrains = new List<Terrain>();
			var terrainSplatmapBlendValues = new Dictionary<Terrain, ComputeBuffer>();

			var contributionHash = stamp.ComputeContributionHash();
			var terrainCount = terrains.Count;

			for (var index = 0; index < terrainCount; index++)
			{
				var terrain = terrains[index];
				var terrainData = terrain.terrainData;
				if (terrainData == null)
				{
					Debug.LogError($"Terrain {terrain.name} has no terrain data, Terrain Molder will not be able to modify terrain");
					continue;
				}
				
				var terrainLayer = GetOrCreateLayer(terrain, stampIndex);
				
				if (ct.IsCancellationRequested || !CheckStampTerrainIntersection(stamp, terrain))
				{
					terrainLayer.MarkNotVisible();
					continue;
				}

				modifiedTerrains.Add(terrain);
				
				var stampData = stamp.GetStampDataForTerrain(terrain);
				var layerHeightmapRenderTexture = terrainLayer.HeightmapRenderTexture;
				layerHeightmapRenderTexture = CreateHeightmapTexture(stampData, terrainData, layerHeightmapRenderTexture);

				if (layerHeightmapRenderTexture == null) continue;

				// Reuse the cached contribution unless the stamp's shape actually changed
				// (hash) or its region no longer matches (first run, stamp moved,
				// resolution changed). The hash + region fully describe the content, so
				// caches survive list reorders and serialization reloads. Position.y /
				// Scale.y-only edits keep the cache.
				var region = new RectInt(stampData.XBase, stampData.ZBase, stampData.XWidth, stampData.ZWidth);
				var contributionRenderTexture = CreateContributionTexture(stampData, terrainLayer.ContributionRenderTexture);
				var recomputeContribution = contributionRenderTexture != terrainLayer.ContributionRenderTexture
											|| terrainLayer.ContributionRegion != region
											|| terrainLayer.ContributionHash != contributionHash;
				terrainLayer.ContributionRenderTexture = contributionRenderTexture;

				var (splatmapBlendValues, heightmapData, heightmapRenderTexture) =
					await HeightMapModifier.ModifyTerrainHeightmap(
						stamp,
						layerHeightmapRenderTexture,
						contributionRenderTexture,
						recomputeContribution,
						blendValuesNeeded,
						stampData,
						terrainData,
						ct);

				if (recomputeContribution)
				{
					// A cancelled pass can leave the contribution partially written;
					// invalidate it so the next pass recomputes it in full.
					var completed = !ct.IsCancellationRequested;
					terrainLayer.ContributionRegion = completed ? region : default;
					terrainLayer.ContributionHash = completed ? contributionHash : 0;
				}

				terrainLayer.UpdateHeightmap(
					heightmapData.SourceRegion,
					heightmapData.Destination,
					heightmapRenderTexture);

				terrainSplatmapBlendValues[terrain] = splatmapBlendValues;

				Progress = (index + 1) / (float)terrainCount * 100f * 0.5f;
			}

			if (terrainCount > 1)
			{
				// Stitching reads CPU-side heights, so sync the modified terrains first.
				foreach (var terrain in modifiedTerrains)
				{
					terrain.terrainData.SyncHeightmap();
				}
				TerrainStitching.StitchTerrains(terrains);
			}
			return (modifiedTerrains, terrainSplatmapBlendValues);
		}
		
		private static async Task ProcessSplatmaps(
			TerrainStamp stamp,
			List<Terrain> modifiedTerrains,
			Dictionary<Terrain, ComputeBuffer> terrainModifications,
			int stampIndex,
			CancellationToken ct)
		{
			var terrainCount = modifiedTerrains.Count;

			for (var index = 0; index < modifiedTerrains.Count; index++)
			{
				var terrain = modifiedTerrains[index];
				if (ct.IsCancellationRequested)
					continue;

				var stampData = stamp.GetStampDataForTerrain(terrain);
				var terrainLayer = GetOrCreateLayer(terrain, stampIndex);

				ModifiedSplatmapData modifiedSplatmapData = default;

				if (terrainModifications.TryGetValue(terrain, out var splatmapBlendValues))
				{
					if (splatmapBlendValues != null)
					{
						if (stampData.SplatmapXWidth <= 0 || stampData.SplatmapZWidth <= 0) continue;
					
						var terrainData = terrain.terrainData;
						modifiedSplatmapData = await SplatmapModifier.ModifyTerrainSplatmap(
							stamp,
							TerrainStampData.TerrainLayerData,
							terrainLayer.HeightmapRenderTexture,
							terrainLayer.SplatmapRenderTextures,
							splatmapBlendValues,
							terrainData,
							stampData,
							ct);
					}
					else
					{
						modifiedSplatmapData = new ModifiedSplatmapData();
					}
				}

				terrainLayer.UpdateSplatmap(
					modifiedSplatmapData.SourceRegion,
					modifiedSplatmapData.Destination,
					modifiedSplatmapData.SplatmapRenderTextures);
				
				Progress = ((index + 1) / (float)terrainCount * 100f * 0.5f) + 50f;
			}
		}

		private static bool CheckStampTerrainIntersection(TerrainStamp stamp, Terrain terrain)
		{
			var stampData = stamp.GetStampDataForTerrain(terrain);
			return stampData.XWidth > 0 && stampData.ZWidth > 0;
		}
		
		/// <summary>
		/// Set the selected stamp index to be updated.
		/// </summary>
		/// <param name="stampIndex"></param>
		public static void SetCurrentStampIndex(int stampIndex) => CurrentStampIndex = stampIndex;

		private static void InitializeBaseTerrainState(List<Terrain> terrains)
		{
			foreach (var terrain in terrains)
			{
				CurrentHeightmapResolution = terrain.terrainData.heightmapResolution;
				currentSplatmapResolution = terrain.terrainData.alphamapResolution;

				var initialLayer = new TerrainStampLayer();

				var heightmapSource = new RectInt(0, 0, terrain.terrainData.heightmapResolution,
					terrain.terrainData.heightmapResolution);
				var destination = new Vector2Int(0, 0);
				var heightmapRT = CreateHeightmapRenderTexture(terrain.terrainData);

				// The base layer sits at the configured base height; stamps build on
				// top of it and resets return the terrain to it.
				var terrainHeight = terrain.terrainData.size.y;
				var baseHeight = TerrainStampData != null ? TerrainStampData.BaseHeight : 0f;
				if (baseHeight > 0f && terrainHeight > 0f)
				{
					FillHeightmapRenderTexture(heightmapRT, Mathf.Clamp01(baseHeight / terrainHeight));
				}

				initialLayer.UpdateHeightmap(heightmapSource, destination, heightmapRT);

				var splatmapSource = new RectInt(0, 0, terrain.terrainData.alphamapWidth,
					terrain.terrainData.alphamapHeight);
				CurrentTerrainLayerCount = terrain.terrainData.alphamapTextures.Length;
				var splatmapRTs = new RenderTexture[CurrentTerrainLayerCount];
				for (var i = 0; i < splatmapRTs.Length; i++)
				{
					splatmapRTs[i] = CreateBaseSplatmapRenderTexture(terrain.terrainData, i);
				}

				initialLayer.UpdateSplatmap(splatmapSource, destination, splatmapRTs);

				InitializeTerrainLayers(terrain, initialLayer);
			}

			// Recreate GPU buffers for any loaded stamps
			if (TerrainStampData != null)
			{
				var stamps = TerrainStampData.Stamps;
				for (var stampIndex = 0; stampIndex < stamps.Count; stampIndex++)
				{
					var stamp = stamps[stampIndex];
					stamp.CalculateStampPropertiesForTerrains(terrains);

					foreach (var terrain in terrains)
					{
						var stampData = stamp.GetStampDataForTerrain(terrain);
						var layer = GetOrCreateLayer(terrain, stampIndex);

						// Stamps with no footprint on this terrain have nothing to
						// restore; their clamped region can sit exactly on the far
						// edge of the heightmap, which the copy and dirty-region
						// calls reject. Leave the layer hidden instead.
						if (stampData.XWidth <= 0 || stampData.ZWidth <= 0)
						{
							layer.DisposeHeightmapRenderTexture();
							layer.CleanupSplatmapTextures();
							layer.SplatmapRenderTextures = null;
							layer.MarkNotVisible();
							continue;
						}

						// Heightmap. The contribution cache is deliberately kept: its
						// content is independent of terrain state, and the hash/region
						// checks invalidate it when the stamp or resolution changes —
						// so reloading stamp data reuses it instead of recomputing.
						layer.DisposeHeightmapRenderTexture();
						var heightmapRT = CreateHeightmapRenderTexture(terrain.terrainData);
						var heightmapSource = new RectInt(stampData.XBase, stampData.ZBase, stampData.XWidth,
							stampData.ZWidth);
						var heightmapDestination = new Vector2Int(stampData.XBase, stampData.ZBase);
						layer.UpdateHeightmap(heightmapSource, heightmapDestination, heightmapRT);

						// Splatmap render textures are created on demand by the splatmap pass.
						// Leave them unset here: seeding blank textures would get restored as
						// black onto the terrain for stamps that never run the splat pass
						// (e.g. stamps without texture rules).
						layer.CleanupSplatmapTextures();
						layer.SplatmapRenderTextures = null;
					}
				}
			}
		}
	}
}