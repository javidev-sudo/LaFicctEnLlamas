using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.Gpu
{
	public static class HeightMapModifier
	{
		private static ComputeShader heightmapComputeShader;

		// Reading mesh.vertices / mesh.triangles allocates a full managed copy each time,
		// so cache the arrays for the most recently used stamp mesh.
		private static Mesh cachedMesh;
		private static Vector3[] cachedVertices;
		private static int[] cachedTriangles;

		private static (Vector3[] vertices, int[] triangles) GetMeshData(Mesh mesh)
		{
			if (cachedMesh != mesh || cachedVertices == null)
			{
				cachedMesh = mesh;
				cachedVertices = mesh.vertices;
				cachedTriangles = mesh.triangles;
			}
			return (cachedVertices, cachedTriangles);
		}

		/// <summary>
		/// Sets the compute shader to use for heightmap modifications.
		/// </summary>
		public static void SetHeightmapComputeShader(ComputeShader shader) => heightmapComputeShader = shader;

		/// <summary>
		/// Applies a stamp to the terrain heightmap. The stamp's own height field (raycast /
		/// texture sample / masks) is only recomputed when <paramref name="recomputeContribution"/>
		/// is true; otherwise the cached contribution texture is re-blended onto the terrain,
		/// which is far cheaper and lets stamps above an edited stamp update quickly.
		/// </summary>
		public static Task<(ComputeBuffer, ModifiedHeightmapData, RenderTexture)> ModifyTerrainHeightmap(
			TerrainStamp terrainStamp,
			RenderTexture heightmapRenderTexture,
			RenderTexture contributionRenderTexture,
			bool recomputeContribution,
			bool blendValuesNeeded,
			StampData stampData,
			TerrainData terrainData,
			CancellationToken cancellationToken)
		{
			if (heightmapComputeShader == null)
				throw new Exception("Heightmap Compute shader is null.");

			var contributionKernel = heightmapComputeShader.FindKernel("heightmap_contribution");
			var compositeKernel = heightmapComputeShader.FindKernel("heightmap_composite");

			// Stamp resources (masks, curves, mesh/spline buffers) are only needed
			// while recomputing the contribution.
			ComputeBuffer widthBuffer = null, heightBuffer = null, keyframeBuffer = null;
			ComputeBuffer vertexBuffer = null, indexBuffer = null, splinePointsBuffer = null, splineDistancesBuffer = null, splineScalesBuffer = null;
			Texture2DArray maskTextureArray = null;

			if (recomputeContribution)
			{
				var terrainStampMask = terrainStamp.Mask;
				var textureList = new List<Texture2D>();
				if (terrainStampMask != null)
				{
					textureList.Add(terrainStampMask);
				}

				GpuHelpers.PassMaskTexturesToComputeShader(heightmapComputeShader, textureList, contributionKernel, out widthBuffer, out heightBuffer, out maskTextureArray);
				GpuHelpers.PassCurvesToShader(heightmapComputeShader, new List<AnimationCurve>{terrainStamp.MaskCurve}, contributionKernel, out keyframeBuffer);

				SetContributionConstants(terrainStamp, contributionRenderTexture, stampData, terrainData, contributionKernel, out vertexBuffer, out indexBuffer, out splinePointsBuffer, out splineDistancesBuffer, out splineScalesBuffer);
			}

			var terrainRes = terrainData.heightmapResolution;
			var heightmapSize = terrainRes * terrainRes;
			// Blend values are only consumed by the splatmap pass; when it won't run,
			// bind a tiny dummy buffer and tell the shader not to write blend values,
			// avoiding a heightmap-sized allocation per update.
			var blendBuffer = blendValuesNeeded && heightmapSize > 0
				? new ComputeBuffer(heightmapSize, sizeof(float))
				: new ComputeBuffer(1, sizeof(float));
			heightmapComputeShader.SetBuffer(compositeKernel, ShaderProperties.SplatMapBlendValuesID, blendBuffer);

			SetCompositeConstants(terrainStamp, heightmapRenderTexture, contributionRenderTexture, stampData, terrainData, compositeKernel);
			heightmapComputeShader.SetInt(ShaderProperties.WriteBlendValues, blendValuesNeeded ? 1 : 0);

			var chunkSize = TerrainManager.TerrainStampData.LiveFieldUpdates
				? stampData.XWidth
				: TerrainManager.MAX_CHUNK_SIZE;
			var chunkSizeX = Mathf.Min(chunkSize, stampData.XWidth);
			var chunkSizeY = Mathf.Min(chunkSize, stampData.ZWidth);

			// Splat-only stamps never modify heights, so skip copying back to the terrain.
			var writesHeights = terrainStamp.StampType != StampType.SplatmapOnly;

			// Process the heightmap region in chunks.
			for (var y = 0; y < stampData.ZWidth; y += chunkSizeY)
			{
				if (cancellationToken.IsCancellationRequested)
					break;

				for (var x = 0; x < stampData.XWidth; x += chunkSizeX)
				{
					if (cancellationToken.IsCancellationRequested)
						break;

					var destX = stampData.XBase + x;
					var destY = stampData.ZBase + y;
					var allowedWidth = terrainRes - destX;
					var allowedHeight = terrainRes - destY;
					var currentChunkSizeX = Mathf.Min(chunkSizeX, stampData.XWidth - x);
					var currentChunkSizeY = Mathf.Min(chunkSizeY, stampData.ZWidth - y);
					var copyWidth = Mathf.Min(currentChunkSizeX, allowedWidth);
					var copyHeight = Mathf.Min(currentChunkSizeY, allowedHeight);

					heightmapComputeShader.SetInts(ShaderProperties.ChunkOffsetID, x, y);

					//[numthreads(8,8,1)]
					var dispatchX = Mathf.CeilToInt(copyWidth / 8f);
					var dispatchY = Mathf.CeilToInt(copyHeight / 8f);
					if (dispatchX > 0 && dispatchY > 0)
					{
						if (recomputeContribution)
						{
							heightmapComputeShader.Dispatch(contributionKernel, dispatchX, dispatchY, 1);
						}
						heightmapComputeShader.Dispatch(compositeKernel, dispatchX, dispatchY, 1);
					}

					if (writesHeights)
					{
						Graphics.CopyTexture(
							heightmapRenderTexture, 0, 0,
							x, y, copyWidth, copyHeight,
							terrainData.heightmapTexture, 0, 0,
							destX, destY
						);
					}
				}
			}

			// Mark the whole modified region dirty once instead of per chunk.
			if (writesHeights && stampData.XWidth > 0 && stampData.ZWidth > 0)
			{
				MarkDirtyHeightmapRegion(terrainData, stampData.XBase, stampData.ZBase, stampData.XWidth, stampData.ZWidth);
			}

			widthBuffer?.Release();
			heightBuffer?.Release();
			keyframeBuffer?.Release();
			vertexBuffer?.Release();
			indexBuffer?.Release();
			splinePointsBuffer?.Release();
			splineDistancesBuffer?.Release();
			splineScalesBuffer?.Release();
			if (maskTextureArray != null)
				UnityEngine.Object.DestroyImmediate(maskTextureArray);

			var modifiedData = new ModifiedHeightmapData(
				new RectInt(0, 0, stampData.XWidth, stampData.ZWidth),
				new Vector2Int(stampData.XBase, stampData.ZBase),
				heightmapRenderTexture
			);
			return Task.FromResult((blendBuffer, modifiedData, heightmapRenderTexture));
		}

		/// <summary>
		/// Sets the parameters used by the composite kernel; needed on every update.
		/// </summary>
		private static void SetCompositeConstants(
			TerrainStamp terrainStamp,
			RenderTexture heightmapRenderTexture,
			RenderTexture contributionRenderTexture,
			StampData stampData,
			TerrainData terrainData,
			int kernel)
		{
			heightmapComputeShader.SetTexture(kernel, ShaderProperties.TerrainHeightmapID, heightmapRenderTexture);
			heightmapComputeShader.SetTexture(kernel, ShaderProperties.StampContribution, contributionRenderTexture);

			heightmapComputeShader.SetInts(ShaderProperties.StampSizeID, stampData.XWidth, stampData.ZWidth);
			// The stamp's Y is relative to the terrain's Y position, so the offset
			// is simply that Y over the terrain's height range — stamps ride along
			// when the terrain itself is moved vertically.
			heightmapComputeShader.SetFloat(ShaderProperties.HeightOffsetID,
				terrainStamp.Position.y / terrainData.size.y);
			heightmapComputeShader.SetInt(ShaderProperties.AdditiveID, terrainStamp.Additive ? 1 : 0);
			heightmapComputeShader.SetFloat(ShaderProperties.StampYScaleID, stampData.StampScale.y);
			heightmapComputeShader.SetInt(ShaderProperties.HeightmapResolutionID, terrainData.heightmapResolution);
			// Both kernels read the stamp type; set it here because the contribution
			// constants are skipped when the cached contribution is reused.
			heightmapComputeShader.SetInt(ShaderProperties.StampTypeID, (int)terrainStamp.StampType);
			// Applied at composite time so switching modes reuses the cached contribution.
			heightmapComputeShader.SetInt(ShaderProperties.SplineHeightModeId, (int)terrainStamp.SplineHeightMode);
		}

		/// <summary>
		/// Sets the parameters used by the contribution kernel; only needed when the
		/// stamp itself has changed and its height field must be recomputed.
		/// </summary>
		private static void SetContributionConstants(
			TerrainStamp terrainStamp,
			RenderTexture contributionRenderTexture,
			StampData stampData,
			TerrainData terrainData,
			int kernel,
			out ComputeBuffer vertexBuffer,
			out ComputeBuffer indexBuffer,
			out ComputeBuffer splinePointsBuffer,
			out ComputeBuffer splineDistancesBuffer,
			out ComputeBuffer splineScalesBuffer)
		{
			heightmapComputeShader.SetTexture(kernel, ShaderProperties.StampContributionRW, contributionRenderTexture);

			// World-space mapping, used by mesh and spline stamps.
			// heightmapScale is size / (resolution - 1): the world distance between heightmap texels.
			var terrainHeightmapScale = terrainData.heightmapScale;
			heightmapComputeShader.SetVector(ShaderProperties.HeightmapScale, new Vector4(terrainHeightmapScale.x, terrainHeightmapScale.z));
			heightmapComputeShader.SetVector(ShaderProperties.TerrainPosition, stampData.TerrainPosition);
			heightmapComputeShader.SetFloat(ShaderProperties.TerrainSizeY, terrainData.size.y);

			// Blend shaping (splat-only footprint/strength, edge noise).
			heightmapComputeShader.SetInt(ShaderProperties.SplatShapeId, (int)terrainStamp.SplatShape);
			heightmapComputeShader.SetFloat(ShaderProperties.SplatStrength, terrainStamp.Strength);
			heightmapComputeShader.SetFloat(ShaderProperties.NoiseStrength, terrainStamp.NoiseStrength);
			heightmapComputeShader.SetFloat(ShaderProperties.NoiseScale, terrainStamp.NoiseScale);

			// Spline path data.
			if (terrainStamp.StampType == StampType.Spline
				&& stampData.SplineWorldPoints != null && stampData.SplineWorldPoints.Count >= 2)
			{
				var splinePoints = stampData.SplineWorldPoints;
				splinePointsBuffer = new ComputeBuffer(splinePoints.Count, sizeof(float) * 3);
				splinePointsBuffer.SetData(splinePoints);
				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.SplinePoints, splinePointsBuffer);
				heightmapComputeShader.SetInt(ShaderProperties.SplinePointCount, splinePoints.Count);
				heightmapComputeShader.SetFloat(ShaderProperties.SplineHalfWidth, terrainStamp.SplineWidth * 0.5f);
				heightmapComputeShader.SetFloat(ShaderProperties.SplineFalloff, Mathf.Max(terrainStamp.SplineFalloff, 0.01f));

				// Cumulative arclength per point, used to map the height texture
				// along the path.
				var distances = new float[splinePoints.Count];
				var totalLength = 0f;
				for (var i = 1; i < splinePoints.Count; i++)
				{
					var a = splinePoints[i - 1];
					var b = splinePoints[i];
					totalLength += new Vector2(b.x - a.x, b.z - a.z).magnitude;
					distances[i] = totalLength;
				}

				splineDistancesBuffer = new ComputeBuffer(distances.Length, sizeof(float));
				splineDistancesBuffer.SetData(distances);
				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.SplineDistances, splineDistancesBuffer);

				// Closed loops: snap the repeat distance so the loop holds a whole
				// number of texture repeats and the tiling wraps seamlessly.
				var repeatDistance = Mathf.Max(terrainStamp.SplineRepeatDistance, 0.01f);
				var repeatCount = 0;
				if (terrainStamp.SplineClosed && totalLength > 0.01f)
				{
					repeatCount = Mathf.Max(1, Mathf.RoundToInt(totalLength / repeatDistance));
					repeatDistance = totalLength / repeatCount;
				}
				heightmapComputeShader.SetInt(ShaderProperties.SplineClosedId, terrainStamp.SplineClosed ? 1 : 0);
				heightmapComputeShader.SetInt(ShaderProperties.SplineRepeatCount, repeatCount);

				// Per-point scales (missing entries count as 1).
				var scales = new float[splinePoints.Count];
				var sampledScales = stampData.SplineWorldScales;
				for (var i = 0; i < scales.Length; i++)
				{
					scales[i] = sampledScales != null && i < sampledScales.Count ? sampledScales[i] : 1f;
				}
				splineScalesBuffer = new ComputeBuffer(scales.Length, sizeof(float));
				splineScalesBuffer.SetData(scales);
				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.SplineScales, splineScalesBuffer);
				heightmapComputeShader.SetFloat(ShaderProperties.SplineTotalLength, totalLength);
				heightmapComputeShader.SetInt(ShaderProperties.SplineUseTexture, terrainStamp.StampTexture != null ? 1 : 0);
				heightmapComputeShader.SetFloat(ShaderProperties.SplineRepeatDistance, repeatDistance);
				heightmapComputeShader.SetFloat(ShaderProperties.SplineBlendDistance, Mathf.Max(terrainStamp.SplineBlendDistance, 0f));
				// A closed loop has no ends to fade.
				heightmapComputeShader.SetFloat(ShaderProperties.SplineEndFade,
					terrainStamp.SplineClosed ? 0f : Mathf.Max(terrainStamp.SplineEndFade, 0f));
				heightmapComputeShader.SetFloat(ShaderProperties.SplineTextureRotation, terrainStamp.SplineTextureRotation * Mathf.Deg2Rad);
				heightmapComputeShader.SetFloat(ShaderProperties.SplineRandomRotation, Mathf.Max(terrainStamp.SplineRandomRotation, 0f) * Mathf.Deg2Rad);
				heightmapComputeShader.SetFloat(ShaderProperties.SplineRandomOffset, Mathf.Clamp01(terrainStamp.SplineRandomOffset) * 0.5f);
				heightmapComputeShader.SetFloat(ShaderProperties.SplineEdgeSoftness, Mathf.Clamp(terrainStamp.SplineEdgeSoftness, 0.005f, 0.5f));
			}
			else
			{
				splinePointsBuffer = new ComputeBuffer(1, sizeof(float) * 3);
				splinePointsBuffer.SetData(new[] { Vector3.zero });
				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.SplinePoints, splinePointsBuffer);
				heightmapComputeShader.SetInt(ShaderProperties.SplinePointCount, 0);

				splineDistancesBuffer = new ComputeBuffer(1, sizeof(float));
				splineDistancesBuffer.SetData(new[] { 0f });
				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.SplineDistances, splineDistancesBuffer);

				splineScalesBuffer = new ComputeBuffer(1, sizeof(float));
				splineScalesBuffer.SetData(new[] { 1f });
				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.SplineScales, splineScalesBuffer);

				heightmapComputeShader.SetInt(ShaderProperties.SplineUseTexture, 0);
			}

			// Fallback to black texture if stamp texture is null
			Texture2D stampTexture =
				terrainStamp.StampTexture != null ? terrainStamp.StampTexture : Texture2D.blackTexture;
			heightmapComputeShader.SetTexture(kernel, ShaderProperties.StampTextureID, stampTexture);

			heightmapComputeShader.SetFloat(ShaderProperties.InvXRelativeID, stampData.InvXRelative);
			heightmapComputeShader.SetFloat(ShaderProperties.InvZRelativeID, stampData.InvZRelative);
			heightmapComputeShader.SetFloat(ShaderProperties.XUnRotatedID, stampData.XUnRotated);
			heightmapComputeShader.SetFloat(ShaderProperties.ZUnRotatedID, stampData.ZUnRotated);
			heightmapComputeShader.SetInt(ShaderProperties.XBaseID, stampData.XBase);
			heightmapComputeShader.SetInt(ShaderProperties.ZBaseID, stampData.ZBase);
			heightmapComputeShader.SetInt(ShaderProperties.TextureWidthID, stampTexture.width);
			heightmapComputeShader.SetInt(ShaderProperties.TextureHeightID, stampTexture.height);
			heightmapComputeShader.SetInt(ShaderProperties.HalfTextureWidthID, stampTexture.width / 2);
			heightmapComputeShader.SetInt(ShaderProperties.HalfTextureHeightID, stampTexture.height / 2);
			heightmapComputeShader.SetFloat(ShaderProperties.HalfTextureWidthScaledID, stampData.HalfStampWidth);
			heightmapComputeShader.SetFloat(ShaderProperties.HalfTextureHeightScaledID, stampData.HalfStampHeight);
			heightmapComputeShader.SetFloat(ShaderProperties.CosAngleID, stampData.CosAngle);
			heightmapComputeShader.SetFloat(ShaderProperties.SinAngleID, stampData.SinAngle);

			if (terrainStamp.StampType == StampType.Height3D && terrainStamp.StampMesh != null)
			{
				var mesh = terrainStamp.StampMesh;
				var (vertices, triangles) = GetMeshData(mesh);

				vertexBuffer = new ComputeBuffer(vertices.Length, sizeof(float) * 3);
				indexBuffer = new ComputeBuffer(triangles.Length, sizeof(int));

				vertexBuffer.SetData(vertices);
				indexBuffer.SetData(triangles);

				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.MeshVertices, vertexBuffer);
				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.MeshIndices, indexBuffer);
				heightmapComputeShader.SetInt(ShaderProperties.TriangleCount, triangles.Length / 3);

				var meshInverseTransform = stampData.MeshTransform.inverse;
				heightmapComputeShader.SetMatrix(ShaderProperties.MeshInverseTransform, meshInverseTransform);
				// The ray direction is the same for every texel, so transform it into mesh space once here.
				heightmapComputeShader.SetVector(ShaderProperties.LocalRayDir, meshInverseTransform.MultiplyVector(Vector3.down));

				var bounds = mesh.bounds;
				heightmapComputeShader.SetVector(ShaderProperties.MeshBoundsMin, bounds.min);
				heightmapComputeShader.SetVector(ShaderProperties.MeshBoundsMax, bounds.max);

				heightmapComputeShader.SetFloat(ShaderProperties.MeshBaseY, stampData.MeshWorldBaseY);
				heightmapComputeShader.SetFloat(ShaderProperties.MeshHeightRange, stampData.MeshWorldHeightRange);
			}
			else
			{
				// Provide dummy buffers and values
				vertexBuffer = new ComputeBuffer(1, sizeof(float) * 3);
				indexBuffer = new ComputeBuffer(1, sizeof(int));

				vertexBuffer.SetData(new[] { Vector3.zero });
				indexBuffer.SetData(new[] { 0 });

				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.MeshVertices, vertexBuffer);
				heightmapComputeShader.SetBuffer(kernel, ShaderProperties.MeshIndices, indexBuffer);
				heightmapComputeShader.SetInt(ShaderProperties.TriangleCount, 0);
				heightmapComputeShader.SetFloat(ShaderProperties.MeshBaseY, 0);
				heightmapComputeShader.SetFloat(ShaderProperties.MeshHeightRange, 1);
			}
		}

		/// <summary>
		/// Marks a region of the terrain heightmap as dirty.
		/// </summary>
		private static void MarkDirtyHeightmapRegion(TerrainData terrainData, int destX, int destY, int width, int height)
		{
			var rect = new RectInt(destX, destY, width, height);
			terrainData.DirtyHeightmapRegion(rect, TerrainHeightmapSyncControl.None);
		}
	}
}
