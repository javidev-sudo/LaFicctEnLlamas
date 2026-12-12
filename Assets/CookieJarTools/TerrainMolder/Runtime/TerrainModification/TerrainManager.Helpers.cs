using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	public static partial class TerrainManager
	{
		private static RenderTexture CreateHeightmapRenderTexture(TerrainData terrainData)
		{
			var heightmapTexture = terrainData.heightmapTexture;

			var heightmapRenderTexture = new RenderTexture(heightmapTexture.width, heightmapTexture.height, 0,
				RenderTextureFormat.R16)
			{
				enableRandomWrite = true,
				useMipMap = false,
				autoGenerateMips = false
			};
			heightmapRenderTexture.Create();

			return heightmapRenderTexture;
		}

		/// <summary>
		/// Fills a heightmap render texture with a uniform normalised height.
		/// Used to seed the base layer at the configured base height.
		/// </summary>
		private static void FillHeightmapRenderTexture(RenderTexture heightmapRenderTexture, float normalizedHeight)
		{
			var previous = RenderTexture.active;
			RenderTexture.active = heightmapRenderTexture;
			GL.Clear(false, true, new Color(normalizedHeight, 0f, 0f, 0f));
			RenderTexture.active = previous;
		}
		
		private static RenderTexture CreateHeightmapTexture(
			StampData stampData,
			TerrainData terrainData,
			RenderTexture heightmapRenderTexture)
		{
			// Create a Texture2D to store the heightmap
			var heightmapTexture = terrainData.heightmapTexture;
			
			if (stampData.XWidth <= 0 || stampData.ZWidth <= 0) return heightmapRenderTexture;

			// Create data for the compute shader
			if (heightmapRenderTexture == null
				|| heightmapRenderTexture.width != stampData.XWidth
				|| heightmapRenderTexture.height != stampData.ZWidth)
			{
				if (heightmapRenderTexture != null)
				{
					heightmapRenderTexture.Release();
					Object.DestroyImmediate(heightmapRenderTexture);
				}

				heightmapRenderTexture = new RenderTexture(stampData.XWidth, stampData.ZWidth, 0, RenderTextureFormat.R16)
				{
					enableRandomWrite = true
				};
				heightmapRenderTexture.Create();
			}
			
			Graphics.CopyTexture(
				heightmapTexture, 
				0, 0, 
				stampData.XBase, stampData.ZBase, 
				stampData.XWidth, stampData.ZWidth, 
				heightmapRenderTexture,
				0, 0, 
				0, 0
			);

			return heightmapRenderTexture;
		}
		
		/// <summary>
		/// Creates (or resizes) the render texture holding a stamp's cached contribution
		/// (r = stamp height, g = blend value) for its heightmap region.
		/// </summary>
		private static RenderTexture CreateContributionTexture(StampData stampData, RenderTexture contributionRenderTexture)
		{
			if (stampData.XWidth <= 0 || stampData.ZWidth <= 0) return contributionRenderTexture;

			if (contributionRenderTexture == null
				|| contributionRenderTexture.width != stampData.XWidth
				|| contributionRenderTexture.height != stampData.ZWidth)
			{
				if (contributionRenderTexture != null)
				{
					contributionRenderTexture.Release();
					Object.DestroyImmediate(contributionRenderTexture);
				}

				contributionRenderTexture = new RenderTexture(stampData.XWidth, stampData.ZWidth, 0, RenderTextureFormat.ARGBFloat)
				{
					enableRandomWrite = true
				};
				contributionRenderTexture.Create();
			}

			return contributionRenderTexture;
		}

		private static RenderTexture CreateSplatmapRenderTexture(TerrainData terrainData)
		{
			var width = terrainData.alphamapWidth;
			var height = terrainData.alphamapHeight;

			var rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
			{
				dimension = TextureDimension.Tex2D,
				enableRandomWrite = true,
				useMipMap = false,
				autoGenerateMips = false,
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Point
			};

			rt.Create();
			return rt;
		}
		
		private static RenderTexture CreateBaseSplatmapRenderTexture(TerrainData terrainData, int layerIndex)
		{
			var width = terrainData.alphamapWidth;
			var height = terrainData.alphamapHeight;

			var rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
			{
				dimension = TextureDimension.Tex2D,
				enableRandomWrite = true,
				useMipMap = false,
				autoGenerateMips = false,
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Point
			};

			rt.Create();

			var tex = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
	
			// Red for layer 0, black for others
			var fillColor = layerIndex == 0 ? new Color(1f, 0f, 0f, 0f) : Color.clear;

			var pixels = new Color[width * height];
			Array.Fill(pixels, fillColor);
			tex.SetPixels(pixels);
			tex.Apply();

			Graphics.Blit(tex, rt);
			Object.DestroyImmediate(tex);

			return rt;
		}
	}
}