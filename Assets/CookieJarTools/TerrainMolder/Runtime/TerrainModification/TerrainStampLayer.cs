using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	/// <summary>
	/// Contains both heightmap and splatmap stamp data and handles copying them to a terrain.
	/// </summary>
	public class TerrainStampLayer
	{
		// Heightmap stamp data.
		public RectInt Source { get; set; }
		public Vector2Int Destination { get; set; }
		public RenderTexture HeightmapRenderTexture { get; set; }
		private Queue<RenderTexture> OldHeightmapTexturesToCleanUp = new Queue<RenderTexture>();

		// Splatmap stamp data.
		public RectInt SplatmapSource { get; set; }
		public Vector2Int SplatmapDestination { get; set; }
		public RenderTexture[] SplatmapRenderTextures { get; set; }

		// Cached stamp contribution: the stamp's own height field before it is blended
		// with the terrain, so unchanged stamps can be re-applied without recomputing
		// their raycasts / texture samples. The content hash plus region identify the
		// cache, so it survives list reorders and serialization reloads.
		public RenderTexture ContributionRenderTexture { get; set; }
		public RectInt ContributionRegion { get; set; }
		public int ContributionHash { get; set; }
		
		public bool StampIsOnTerrain { get; set; }

		/// <summary>
		/// Updates the heightmap stamp data.
		/// </summary>
		public void UpdateHeightmap(RectInt source, Vector2Int destination, RenderTexture heightmapRenderTexture)
		{
			Source = source;
			Destination = destination;
			if (HeightmapRenderTexture != null && !Equals(HeightmapRenderTexture, heightmapRenderTexture))
			{
				OldHeightmapTexturesToCleanUp.Enqueue(HeightmapRenderTexture);
			}
			HeightmapRenderTexture = heightmapRenderTexture;

			StampIsOnTerrain = true;
		}

		/// <summary>
		/// Releases heightmap render textures that were replaced by a resolution or
		/// terrain change and are queued for disposal.
		/// </summary>
		public void CleanupOldHeightmapTextures()
		{
			for (var i = 0; i < OldHeightmapTexturesToCleanUp.Count; i++)
			{
				var heightmapTexture = OldHeightmapTexturesToCleanUp.Dequeue();
				if (heightmapTexture != null)
				{
					heightmapTexture.Release();
					Object.DestroyImmediate(heightmapTexture);
				}
			}
		}

		/// <summary>
		/// Updates the splatmap stamp data.
		/// </summary>
		public void UpdateSplatmap(RectInt source, Vector2Int destination, RenderTexture[] splatmapRenderTextures)
		{
			SplatmapSource = source;
			SplatmapDestination = destination;
			
			SplatmapRenderTextures = splatmapRenderTextures;
			
			StampIsOnTerrain = true;
		}

		/// <summary>
		/// Releases this layer's cached splatmap render textures.
		/// </summary>
		public void CleanupSplatmapTextures()
		{
			DisposeSplatmapRenderTextures();
		}

		/// <summary>
		/// Copies heightmap and splatmap data from the stored render textures to the corresponding
		/// textures on the given terrain.
		/// </summary>
		/// <param name="terrain">Terrain to update.</param>
		public void SetTerrainLayer(Terrain terrain)
		{
			if (!StampIsOnTerrain) return;
			
			var terrainData = terrain.terrainData;

			// --- Update Heightmap ---
			// The source-fit check also guards against stale caches: if the terrain's
			// heightmap resolution changed since this layer was stored, the region no
			// longer matches the cached texture and the copy must be skipped (the next
			// full pass rebuilds the layer at the new resolution).
			if (HeightmapRenderTexture != null
			    && Source.width > 0 && Source.height > 0
			    && IsRectInBounds(Source, terrainData.heightmapResolution)
			    && RegionFitsSource(HeightmapRenderTexture, Source))
			{
				if (RegionFits(terrainData.heightmapTexture, Destination, Source))
				{
					Graphics.CopyTexture(
						HeightmapRenderTexture, 0, 0,
						Source.x, Source.y, Source.width, Source.height,
						terrainData.heightmapTexture, 0, 0,
						Destination.x, Destination.y
					);
				}
				else
				{
					var clamped = ClampRegionToFit(Source, terrainData.heightmapTexture, Destination);
					if (clamped.width <= 0 || clamped.height <= 0)
					{
						Debug.LogWarning("Heightmap region does not fit in destination texture. Skipping copy.");
					}
					else
					{
						Graphics.CopyTexture(
							HeightmapRenderTexture, 0, 0,
							clamped.x, clamped.y, clamped.width, clamped.height,
							terrainData.heightmapTexture, 0, 0,
							Destination.x, Destination.y
						);
						Debug.LogWarning("Clamped heightmap region to fit the destination texture bounds.");
					}
				}
				terrainData.DirtyHeightmapRegion(Source, TerrainHeightmapSyncControl.None);
			}

			// --- Update Splatmap ---
			if (SplatmapRenderTextures == null || SplatmapRenderTextures.Length <= 0)
				return;
			if (terrainData.alphamapTextureCount <= 0)
				return;
			if (SplatmapSource.width > 0 && SplatmapSource.height > 0
			    && IsRectInBounds(SplatmapSource, terrainData.alphamapResolution))
			{
				// Each cached render texture maps 1:1 onto an alphamap texture
				// (four layer weights per texture); never index past either side.
				var splatmapCount = Mathf.Min(SplatmapRenderTextures.Length, terrainData.alphamapTextureCount);
				for (var i = 0; i < splatmapCount; i++)
				{
					var splatmapRT = SplatmapRenderTextures[i];
					if (splatmapRT == null || !RegionFitsSource(splatmapRT, SplatmapSource)) continue;

					Texture destAlphamap = terrainData.GetAlphamapTexture(i);
					if (RegionFits(destAlphamap, SplatmapDestination, SplatmapSource))
					{
						Graphics.CopyTexture(
							splatmapRT, 0, 0,
							SplatmapSource.x, SplatmapSource.y,
							SplatmapSource.width, SplatmapSource.height,
							destAlphamap, 0, 0,
							SplatmapDestination.x, SplatmapDestination.y
						);
					}
					else
					{
						var clamped = ClampRegionToFit(SplatmapSource, destAlphamap, SplatmapDestination);
						if (clamped.width <= 0 || clamped.height <= 0)
						{
							//Skipping applying, this probably doesn't exist on this layer
						}
						else
						{
							Graphics.CopyTexture(
								splatmapRT, 0, 0,
								clamped.x, clamped.y,
								clamped.width, clamped.height,
								destAlphamap, 0, 0,
								SplatmapDestination.x, SplatmapDestination.y
							);
						}
					}
					
					terrainData.DirtyTextureRegion(TerrainData.AlphamapTextureName, SplatmapSource, true);
				}
			}
		}

		/// <summary>
		/// Returns true if the region can be read from the source texture without exceeding its bounds.
		/// </summary>
		private bool RegionFitsSource(Texture src, RectInt region)
		{
			return region.x >= 0 && region.y >= 0 &&
				   region.x + region.width <= src.width &&
				   region.y + region.height <= src.height;
		}

		/// <summary>
		/// Returns true if the destination texture can contain the region (starting at dstOffset) without exceeding its bounds.
		/// </summary>
		private bool RegionFits(Texture dst, Vector2Int dstOffset, RectInt region)
		{
			return (dstOffset.x + region.width <= dst.width) && (dstOffset.y + region.height <= dst.height);
		}

		/// <summary>
		/// Clamps a source region so that when copied to a destination texture at dstOffset,
		/// the region will not exceed the destination texture's bounds.
		/// Ensures that the clamped width and height are not negative.
		/// </summary>
		private RectInt ClampRegionToFit(RectInt src, Texture dst, Vector2Int dstOffset)
		{
			// Compute maximum allowed width and height from destination offset.
			var maxWidth = Mathf.Max(0, dst.width - dstOffset.x);
			var maxHeight = Mathf.Max(0, dst.height - dstOffset.y);

			// Clamp source region dimensions.
			var clampedWidth = Mathf.Clamp(src.width, 0, maxWidth);
			var clampedHeight = Mathf.Clamp(src.height, 0, maxHeight);

			// Return a new RectInt with the clamped size. 
			// Note: src.x and src.y remain unchanged here.
			return new RectInt(src.x, src.y, clampedWidth, clampedHeight);
		}

		/// <summary>
		/// Checks if a given rectangle is within the bounds of a texture based on the provided resolution.
		/// </summary>
		private bool IsRectInBounds(RectInt rect, int resolution)
		{
			return rect.x >= 0 && rect.y >= 0 &&
				   rect.x + rect.width <= resolution &&
				   rect.y + rect.height <= resolution;
		}

		/// <summary>
		/// Releases allocated GPU resources.
		/// </summary>
		public void Dispose()
		{
			DisposeHeightmapRenderTexture();

			DisposeContributionRenderTexture();

			DisposeSplatmapRenderTextures();
		}

		/// <summary>
		/// Releases the cached contribution render texture and invalidates its region
		/// and hash, forcing the stamp to recompute its contribution on the next update.
		/// </summary>
		public void DisposeContributionRenderTexture()
		{
			if (ContributionRenderTexture != null)
			{
				ContributionRenderTexture.Release();
				Object.DestroyImmediate(ContributionRenderTexture);
				ContributionRenderTexture = null;
			}
			ContributionRegion = default;
			ContributionHash = 0;
		}

		/// <summary>
		/// Releases the cached heightmap render texture for this layer.
		/// </summary>
		public void DisposeHeightmapRenderTexture()
		{
			if (HeightmapRenderTexture != null)
			{
				HeightmapRenderTexture.Release();
				Object.DestroyImmediate(HeightmapRenderTexture);
				HeightmapRenderTexture = null;
			}
		}

		private void DisposeSplatmapRenderTextures()
		{
			if (SplatmapRenderTextures != null)
			{
				for (var i = 0; i < SplatmapRenderTextures.Length; i++)
				{
					var rt = SplatmapRenderTextures[i];
					if (rt == null) continue;
					rt.Release();
					Object.DestroyImmediate(rt);
				}
			}
		}

		/// <summary>
		/// Flags the stamp as not touching this terrain, so <see cref="SetTerrainLayer"/>
		/// skips it. The cached textures are kept in case the stamp moves back.
		/// </summary>
		public void MarkNotVisible()
		{
			StampIsOnTerrain = false;
		}
	}
}
