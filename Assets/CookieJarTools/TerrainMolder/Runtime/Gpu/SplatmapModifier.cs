using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CookieJarTools.TerrainMolder.Runtime.Gpu
{
	public static class SplatmapModifier
	{
		private static ComputeShader splatmapComputeShader;

		/// <summary>
		/// Sets the compute shader to use for splatmap modifications.
		/// </summary>
		/// <param name="shader">The compute shader instance.</param>
		public static void SetSplatmapComputeShader(ComputeShader shader) => splatmapComputeShader = shader;
		
		/// <summary>
		/// Modifies the terrain splatmap by dispatching compute shader work in chunks,
		/// then copies the processed chunks to the terrain's alphamap textures.
		/// </summary>
		/// <param name="terrainStamp">The stamp parameters.</param>
		/// <param name="terrainLayerMap">Data for terrain layers.</param>
		/// <param name="heightmapRenderTexture">A texture containing heightmap data.</param>
		/// <param name="splatmapRenderTextures">Render textures for each splatmap layer.</param>
		/// <param name="splatmapBlendValues">ComputeBuffer containing blend values.</param>
		/// <param name="terrainData">The terrain data to update.</param>
		/// <param name="stampData">Stamp data (region and scale information).</param>
		/// <param name="cancellationToken">Token to cancel processing.</param>
		/// <returns>Modified splatmap data container.</returns>
		public static async Task<ModifiedSplatmapData> ModifyTerrainSplatmap(
			TerrainStamp terrainStamp,
			TerrainLayerData terrainLayerMap,
			Texture heightmapRenderTexture,
			RenderTexture[] splatmapRenderTextures,
			ComputeBuffer splatmapBlendValues,
			TerrainData terrainData,
			StampData stampData,
			CancellationToken cancellationToken)
		{
			if (splatmapComputeShader == null)
				throw new InvalidOperationException("Splatmap ComputeShader not initialized");

			var kernel = splatmapComputeShader.FindKernel("splatmap_modification");
			
			var layerCount = GetTextureIndex(terrainLayerMap.GetUsedTerrainLayersCount() - 1) + 1;
			if (splatmapRenderTextures == null || splatmapRenderTextures.Length != layerCount)
			{
				var newTextures = new RenderTexture[layerCount];
				for (var i = 0; i < layerCount; i++)
				{
					newTextures[i] = (i < splatmapRenderTextures?.Length) ? splatmapRenderTextures[i] : null;
				}

				splatmapRenderTextures = newTextures;
			}

			var (ruleBuffer, keyframeBuffer) = PrepareComputeShader(
				terrainStamp,
				terrainLayerMap,
				heightmapRenderTexture,
				ref splatmapRenderTextures,
				splatmapBlendValues,
				terrainData,
				stampData,
				kernel);

			await ProcessSplatmapChunks(
				splatmapRenderTextures,
				terrainData,
				stampData,
				cancellationToken,
				kernel,
				layerCount);

			ruleBuffer.Release();
			ruleBuffer.Dispose();
			keyframeBuffer.Release();
			keyframeBuffer.Dispose();

			// Create ModifiedSplatmapData from the processed render textures.
			var sourceRect = new RectInt(0, 0, stampData.SplatmapXWidth, stampData.SplatmapZWidth);
			var destination = new Vector2Int(stampData.SplatmapXBase, stampData.SplatmapZBase);
			return new ModifiedSplatmapData(sourceRect, destination, splatmapRenderTextures);
		}

		/// <summary>
		/// Processes the splatmap in chunks for each texture layer.
		/// For each chunk, the compute shader is dispatched, a GPU copy is performed,
		/// and the region is marked as dirty.
		/// </summary>
		private static Task ProcessSplatmapChunks(
			RenderTexture[] splatmapRenderTextures,
			TerrainData terrainData,
			StampData stampData,
			CancellationToken cancellationToken,
			int modificationKernel,
			int layerCount)
		{
			var alphamapWidth = terrainData.alphamapWidth;
			var alphamapHeight = terrainData.alphamapHeight;
			var chunkSize = TerrainManager.TerrainStampData.LiveFieldUpdates
				? stampData.XWidth
				: TerrainManager.MAX_CHUNK_SIZE;

			var chunkSizeX = Mathf.Min(chunkSize, stampData.SplatmapXWidth);
			var chunkSizeY = Mathf.Min(chunkSize, stampData.SplatmapZWidth);

			var textureCount = splatmapRenderTextures.Length;

			// The bound textures don't change per chunk, so set them once before the loop.
			RenderTexture fallback = null;
			if (textureCount < ShaderProperties.SplatmapIds.Length)
			{
				fallback = new RenderTexture(4, 4, 0, RenderTextureFormat.ARGB32)
				{
					enableRandomWrite = true
				};
				fallback.Create();
			}

			// Note: _AlphaMapLayers holds the used LAYER count (set in
			// PrepareComputeShader); layerCount here is the render texture count.
			for (var slot = 0; slot < ShaderProperties.SplatmapIds.Length; slot++)
			{
				splatmapComputeShader.SetTexture(modificationKernel, ShaderProperties.SplatmapIds[slot],
					slot < textureCount ? splatmapRenderTextures[slot] : fallback);
			}

			for (var y = 0; y < stampData.SplatmapZWidth; y += chunkSizeY)
			{
				if (cancellationToken.IsCancellationRequested)
					break;

				for (var x = 0; x < stampData.SplatmapXWidth; x += chunkSizeX)
				{
					var currentChunkSizeX = Mathf.Min(chunkSizeX, stampData.SplatmapXWidth - x);
					var currentChunkSizeY = Mathf.Min(chunkSizeY, stampData.SplatmapZWidth - y);
					var destX = stampData.SplatmapXBase + x;
					var destY = stampData.SplatmapZBase + y;
					var allowedWidth = alphamapWidth - destX;
					var allowedHeight = alphamapHeight - destY;
					var copyWidth = Mathf.Min(currentChunkSizeX, allowedWidth);
					var copyHeight = Mathf.Min(currentChunkSizeY, allowedHeight);

					var dispatchX = Mathf.CeilToInt(copyWidth / 8f);
					var dispatchY = Mathf.CeilToInt(copyHeight / 8f);

					splatmapComputeShader.SetInts(ShaderProperties.ChunkOffsetID, x, y);
					splatmapComputeShader.Dispatch(modificationKernel, dispatchX, dispatchY, 1);

					for (var layer = 0; layer < textureCount; layer++)
					{
						Graphics.CopyTexture(
							splatmapRenderTextures[layer], 0, 0,
							x, y, copyWidth, copyHeight,
							terrainData.GetAlphamapTexture(layer), 0, 0,
							destX, destY
						);
					}
				}
			}

			// Mark the whole modified region dirty once instead of per chunk per layer.
			if (stampData.SplatmapXWidth > 0 && stampData.SplatmapZWidth > 0)
			{
				MarkDirtyRegion(terrainData, stampData.SplatmapXBase, stampData.SplatmapZBase,
					stampData.SplatmapXWidth, stampData.SplatmapZWidth);
			}

			if (fallback != null)
			{
				fallback.Release();
				Object.DestroyImmediate(fallback);
			}

			return Task.CompletedTask;
		}

		/// <summary>
		/// Marks a region of the terrain's splatmap texture as dirty.
		/// </summary>
		private static void MarkDirtyRegion(TerrainData terrainData, int destX, int destY, int width, int height)
		{
			var dirtyRect = new RectInt(destX, destY, width, height);
			terrainData.DirtyTextureRegion(TerrainData.AlphamapTextureName, dirtyRect, true);
		}

		/// <summary>
		/// Converts a channel index to a texture index (grouping 4 channels per texture).
		/// </summary>
		private static int GetTextureIndex(int channelIndex) => channelIndex / 4;

		/// <summary>
		/// Prepares the compute shader with constant parameters and initializes splatmap RenderTextures.
		/// </summary>
		private static (ComputeBuffer ruleBuffer, ComputeBuffer keyframeBuffer) PrepareComputeShader(
			TerrainStamp terrainStamp,
			TerrainLayerData terrainLayerMap,
			Texture heightmapRenderTexture,
			ref RenderTexture[] splatmapRenderTextures,
			ComputeBuffer splatmapBlendValues,
			TerrainData terrainData,
			StampData stampData,
			int kernel)
		{
			var ruleBuffer = GpuHelpers.PassTextureRulesToShader(splatmapComputeShader, terrainStamp.GetActiveTextureRules(), terrainLayerMap, kernel, out var blendCurves);
			
			GpuHelpers.PassCurvesToShader(splatmapComputeShader, blendCurves, kernel, out var keyframeBuffer);

			splatmapComputeShader.SetBuffer(kernel, ShaderProperties.SplatMapBlendValuesID, splatmapBlendValues);
			splatmapComputeShader.SetTexture(kernel, ShaderProperties.TerrainHeightmapID, heightmapRenderTexture);
			splatmapComputeShader.SetInt(ShaderProperties.AdditiveID, terrainStamp.Additive ? 1 : 0);
			splatmapComputeShader.SetFloat(ShaderProperties.HeightmapScaleYID, terrainData.heightmapScale.y);
			splatmapComputeShader.SetInt(ShaderProperties.AlphaMapWidthID, stampData.SplatmapXWidth);
			splatmapComputeShader.SetInt(ShaderProperties.AlphaMapHeightID, stampData.SplatmapZWidth);
			splatmapComputeShader.SetInt(ShaderProperties.AlphaMapXBaseID, stampData.SplatmapXBase);
			splatmapComputeShader.SetInt(ShaderProperties.AlphaMapZBaseID, stampData.SplatmapZBase);
			splatmapComputeShader.SetInt(ShaderProperties.AlphaMapLayersID, terrainLayerMap.GetUsedTerrainLayersCount());
			splatmapComputeShader.SetInt(ShaderProperties.HeightmapResolutionID, terrainData.heightmapResolution);
			var stampTexture = terrainStamp.StampTexture;
			splatmapComputeShader.SetInt(ShaderProperties.HalfTextureWidthID, stampTexture != null ? stampTexture.width / 2 : 0);
			splatmapComputeShader.SetInt(ShaderProperties.HalfTextureHeightID, stampTexture != null ? stampTexture.height / 2 : 0);
			splatmapComputeShader.SetFloat(ShaderProperties.HalfTextureWidthScaledID, stampData.HalfStampWidth);
			splatmapComputeShader.SetFloat(ShaderProperties.HalfTextureHeightScaledID, stampData.HalfStampHeight);
			splatmapComputeShader.SetFloat(ShaderProperties.XUnRotatedID, stampData.XUnRotated);
			splatmapComputeShader.SetFloat(ShaderProperties.ZUnRotatedID, stampData.ZUnRotated);
			splatmapComputeShader.SetInt(ShaderProperties.XBaseID, stampData.XBase);
			splatmapComputeShader.SetInt(ShaderProperties.ZBaseID, stampData.ZBase);

			// Mapping from alphamap texels to heightmap texels, so blend values and
			// heights are sampled from the region that was actually written.
			splatmapComputeShader.SetVector(ShaderProperties.AlphaToHeightScale, new Vector4(
				(terrainData.heightmapResolution - 1) / (float)terrainData.alphamapWidth,
				(terrainData.heightmapResolution - 1) / (float)terrainData.alphamapHeight));
			splatmapComputeShader.SetInts(ShaderProperties.HeightRegionSize, stampData.XWidth, stampData.ZWidth);

			for (var i = 0; i < splatmapRenderTextures.Length; i++)
			{
				var alphamapTexture = terrainData.GetAlphamapTexture(i);
				var rt = splatmapRenderTextures[i];
				
				ValidateRenderTexture(ref rt, stampData, alphamapTexture);

				Graphics.CopyTexture(
					alphamapTexture, 0, 0,
					stampData.SplatmapXBase, stampData.SplatmapZBase,
					stampData.SplatmapXWidth, stampData.SplatmapZWidth,
					rt, 0, 0,
					0, 0
				);

				splatmapRenderTextures[i] = rt;
			}

			return (ruleBuffer, keyframeBuffer);
		}

		/// <summary>
		/// Validates (or creates) a RenderTexture for use with the splatmap compute shader.
		/// </summary>
		private static void ValidateRenderTexture(ref RenderTexture rt, StampData stampData, Texture2D referenceTexture)
		{
			var needsRecreate = rt == null
								|| rt.width != stampData.SplatmapXWidth
								|| rt.height != stampData.SplatmapZWidth
								|| rt.useMipMap
								|| !rt.IsCreated();

			if (!needsRecreate) return;
			
			if (rt != null)
			{
				rt.Release();
				Object.DestroyImmediate(rt);
			}

			rt = new RenderTexture(stampData.SplatmapXWidth, stampData.SplatmapZWidth, 0, RenderTextureFormat.ARGB32)
			{
				dimension = TextureDimension.Tex2D,
				enableRandomWrite = true,
				useMipMap = false,
				autoGenerateMips = false
			};
			rt.Create();
		}
	}
}
