// StampData.cs
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	public class StampData
	{
		// Splat-only stamps have no source texture; they cover a nominal square of
		// this many heightmap texels, scaled by the stamp's XZ scale.
		private const int SPLAT_ONLY_STAMP_SIZE = 100;

		public int SplatmapXWidth { get; private set; }
		public int SplatmapZWidth { get; private set; }
		public int SplatmapXBase { get; private set; }
		public int SplatmapZBase { get; private set; }
		public int XBase { get; private set; }
		public int ZBase { get; private set; }
		public int XWidth { get; private set; }
		public int ZWidth { get; private set; }
		public float HalfStampWidth { get; private set; }
		public float HalfStampHeight { get; private set; }
		public Vector3 StampScale { get; private set; }
		public float InvXRelative { get; private set; }
		public float InvZRelative { get; private set; }
		public float XUnRotated { get; private set; }
		public float ZUnRotated { get; private set; }
		public float CosAngle { get; private set; }
		public float SinAngle { get; private set; }
		public Matrix4x4 MeshTransform { get; private set; }
		public float MeshWorldBaseY { get; private set; }
		public float MeshWorldHeightRange { get; private set; }
		public Vector3 TerrainPosition { get; private set; }
		public List<Vector3> SplineWorldPoints { get; private set; }
		public List<float> SplineWorldScales { get; private set; }
		public bool HasData { get; private set; }

		// Spline region bounds in heightmap texels, relative to the stamp position
		// (splines are rarely symmetric around their position).
		private float splineMinX, splineMinZ, splineMaxX, splineMaxZ;

		/// <summary>
		/// Computes everything the GPU passes need to place the stamp on this terrain:
		/// footprint, transforms, heightmap region and splatmap region. Sets
		/// <see cref="HasData"/> to false when the stamp has no usable source.
		/// </summary>
		public void CreateStampData(Terrain terrain, TerrainStamp terrainStamp)
		{
			if (terrainStamp.StampType != StampType.SplatmapOnly
				&& terrainStamp.StampType != StampType.Spline
				&& terrainStamp.StampTexture == null && terrainStamp.StampMesh == null)
			{
				HasData = false;
				return;
			}

			CalculateStampProperties(terrain, terrainStamp);
			CalculateTerrainProperties(terrain, terrainStamp);
			CalculateSplatmapProperties(terrain, terrainStamp);
			HasData = true;
		}

		/// <summary>
		/// Works out the stamp's footprint in heightmap texels for each stamp type:
		/// texture size for 2D stamps, the rotated world AABB (plus the mesh transform)
		/// for 3D stamps, a fixed footprint for splat-only stamps and the sampled
		/// polyline bounds for splines.
		/// </summary>
		public void CalculateStampProperties(Terrain terrain, TerrainStamp terrainStamp)
		{
			StampScale = terrainStamp.Scale;
			TerrainPosition = terrain.GetPosition();

			switch (terrainStamp.StampType)
			{
				case StampType.Height2D:
					var stampTexture = terrainStamp.StampTexture;

					if (stampTexture == null)
					{
						Debug.Log("Missing stamp texture");
						return;
					}

					var stampTextureWidth = Mathf.Ceil(stampTexture.width * StampScale.x);
					var stampTextureHeight = Mathf.Ceil(stampTexture.height * StampScale.z);
					HalfStampWidth = stampTextureWidth / 2f;
					HalfStampHeight = stampTextureHeight / 2f;

					var textureRotationAngle = terrainStamp.Rotation * Mathf.Deg2Rad;
					CosAngle = Mathf.Cos(textureRotationAngle.y);
					SinAngle = Mathf.Sin(textureRotationAngle.y);
					break;

				case StampType.Height3D:
					var stampMesh = terrainStamp.StampMesh;

					if (stampMesh == null)
					{
						Debug.Log("Missing stamp mesh");
						return;
					}

					var bounds = stampMesh.bounds;

					// Avoid a singular (non-invertible) matrix when a scale axis is dragged to zero.
					var scale = StampScale;
					scale.x = Mathf.Abs(scale.x) < 1e-4f ? 1e-4f : scale.x;
					scale.y = Mathf.Abs(scale.y) < 1e-4f ? 1e-4f : scale.y;
					scale.z = Mathf.Abs(scale.z) < 1e-4f ? 1e-4f : scale.z;

					// The terrain feature the user sees is the mesh with its height
					// magnified onto the terrain (local mesh height -> Scale.y as a
					// fraction of the terrain's height range). Bake that magnification
					// into the transform BEFORE the rotation, so rotating tilts the
					// apparent feature like a normal object — not the unmagnified mesh.
					var terrainData = terrain.terrainData;
					var worldScaleY = scale.y * terrainData.size.y / Mathf.Max(bounds.size.y, 1e-4f);

					// Centre the mesh on its bounds so Position is the centre of the stamp,
					// matching how the 2D texture stamps are positioned.
					MeshTransform = Matrix4x4.TRS(terrainStamp.Position, Quaternion.Euler(terrainStamp.Rotation),
										new Vector3(scale.x, worldScaleY, scale.z))
									* Matrix4x4.Translate(-bounds.center);

					// World-space AABB of the transformed mesh bounds (handles rotation on any axis).
					var extents = bounds.extents;
					var worldMin = Vector3.positiveInfinity;
					var worldMax = Vector3.negativeInfinity;
					for (var i = 0; i < 8; i++)
					{
						var corner = bounds.center + new Vector3(
							(i & 1) == 0 ? -extents.x : extents.x,
							(i & 2) == 0 ? -extents.y : extents.y,
							(i & 4) == 0 ? -extents.z : extents.z);
						var worldCorner = MeshTransform.MultiplyPoint3x4(corner);
						worldMin = Vector3.Min(worldMin, worldCorner);
						worldMax = Vector3.Max(worldMax, worldCorner);
					}

					MeshWorldBaseY = worldMin.y;
					// Rotated AABB span — the shader's raycast starts just above this.
					MeshWorldHeightRange = Mathf.Max(0.0001f, worldMax.y - worldMin.y);

					// Convert the world-space footprint to heightmap texel units so the
					// region maths below matches the Height2D convention.
					var texelsPerUnitX = (terrainData.heightmapResolution - 1) / terrainData.size.x;
					var texelsPerUnitZ = (terrainData.heightmapResolution - 1) / terrainData.size.z;
					HalfStampWidth = (worldMax.x - worldMin.x) * 0.5f * texelsPerUnitX;
					HalfStampHeight = (worldMax.z - worldMin.z) * 0.5f * texelsPerUnitZ;

					var rotationAngle = terrainStamp.Rotation * Mathf.Deg2Rad;
					CosAngle = Mathf.Cos(rotationAngle.y);
					SinAngle = Mathf.Sin(rotationAngle.y);
					break;

				case StampType.SplatmapOnly:
					HalfStampWidth = Mathf.Ceil(SPLAT_ONLY_STAMP_SIZE * StampScale.x) / 2f;
					HalfStampHeight = Mathf.Ceil(SPLAT_ONLY_STAMP_SIZE * StampScale.z) / 2f;

					var splatRotationAngle = terrainStamp.Rotation * Mathf.Deg2Rad;
					CosAngle = Mathf.Cos(splatRotationAngle.y);
					SinAngle = Mathf.Sin(splatRotationAngle.y);
					break;

				case StampType.Spline:
				{
					// Bake the path with a flat translation: the stamp's Y position is
					// applied in the composite pass as the height offset, so vertical
					// moves reuse the cached contribution.
					var flatPosition = new Vector3(terrainStamp.Position.x, 0, terrainStamp.Position.z);
					var splineTransform = Matrix4x4.TRS(flatPosition, Quaternion.Euler(terrainStamp.Rotation), StampScale);
					SplineWorldPoints = TerrainStamp.SampleSpline(
						terrainStamp.SplinePoints, terrainStamp.SplinePointScales, splineTransform, 16,
						terrainStamp.SplineClosed, out var sampledScales);
					SplineWorldScales = sampledScales;

					var splineData = terrain.terrainData;
					var splineTexelsPerUnitX = (splineData.heightmapResolution - 1) / splineData.size.x;
					var splineTexelsPerUnitZ = (splineData.heightmapResolution - 1) / splineData.size.z;

					var min = new Vector2(float.MaxValue, float.MaxValue);
					var max = new Vector2(float.MinValue, float.MinValue);
					foreach (var point in SplineWorldPoints)
					{
						min = Vector2.Min(min, new Vector2(point.x, point.z));
						max = Vector2.Max(max, new Vector2(point.x, point.z));
					}

					if (SplineWorldPoints.Count == 0)
					{
						min = max = new Vector2(terrainStamp.Position.x, terrainStamp.Position.z);
					}

					// Expand by the road width and falloff (scaled by the largest
					// per-point scale), then convert to texel offsets relative to
					// the stamp position.
					var maxPointScale = 1f;
					foreach (var pointScale in SplineWorldScales)
					{
						maxPointScale = Mathf.Max(maxPointScale, pointScale);
					}
					var expand = (terrainStamp.SplineWidth * 0.5f + Mathf.Max(terrainStamp.SplineFalloff, 0f)) * maxPointScale;
					splineMinX = (min.x - expand - terrainStamp.Position.x) * splineTexelsPerUnitX;
					splineMaxX = (max.x + expand - terrainStamp.Position.x) * splineTexelsPerUnitX;
					splineMinZ = (min.y - expand - terrainStamp.Position.z) * splineTexelsPerUnitZ;
					splineMaxZ = (max.y + expand - terrainStamp.Position.z) * splineTexelsPerUnitZ;

					HalfStampWidth = (splineMaxX - splineMinX) / 2f;
					HalfStampHeight = (splineMaxZ - splineMinZ) / 2f;
					CosAngle = 1f;
					SinAngle = 0f;
					break;
				}

				case StampType.TerrainAssets:
					break;
			}
		}

		/// <summary>
		/// Converts the stamp's footprint into the heightmap region this terrain needs
		/// to process: the source rect within the stamp and where it lands on the
		/// terrain, clamped to the heightmap bounds.
		/// </summary>
		public void CalculateTerrainProperties(Terrain terrain, TerrainStamp terrainStamp)
		{
			var terrainData = terrain.terrainData;
			var terrainPosition = terrain.GetPosition();
			var relativePosition = terrainStamp.Position - terrainPosition;
			var terrainSize = terrainData.size;
			var coord = new Vector3(
				relativePosition.x / terrainSize.x,
				relativePosition.y / terrainSize.y,
				relativePosition.z / terrainSize.z
			);
			var heightMapResolution = terrainData.heightmapResolution;

			// Texels are spaced size / (resolution - 1) apart, so the texel under a world
			// position is coord * (resolution - 1).
			var locationInTerrain = new Vector3(
				coord.x * (heightMapResolution - 1), 0, coord.z * (heightMapResolution - 1));

			var (minX, minZ, maxX, maxZ) = CalculateStampBounds(terrainStamp);

			XUnRotated = Mathf.Ceil(locationInTerrain.x + minX);
			ZUnRotated = Mathf.Ceil(locationInTerrain.z + minZ);

			var xEndUnRotated = Mathf.Ceil(locationInTerrain.x + maxX);
			var zEndUnRotated = Mathf.Ceil(locationInTerrain.z + maxZ);

			var xRelative = xEndUnRotated - XUnRotated;
			var zRelative = zEndUnRotated - ZUnRotated;

			InvXRelative = 100f / xRelative;
			InvZRelative = 100f / zRelative;

			XBase = Mathf.Clamp(Mathf.FloorToInt(locationInTerrain.x + minX), 0, heightMapResolution);
			ZBase = Mathf.Clamp(Mathf.FloorToInt(locationInTerrain.z + minZ), 0, heightMapResolution);
			var xEnd = Mathf.Clamp(Mathf.CeilToInt(locationInTerrain.x + maxX), 0, heightMapResolution);
			var zEnd = Mathf.Clamp(Mathf.CeilToInt(locationInTerrain.z + maxZ), 0, heightMapResolution);
			XWidth = xEnd - XBase;
			ZWidth = zEnd - ZBase;
		}

		/// <summary>
		/// Converts the heightmap region into the equivalent alphamap region (the two
		/// resolutions usually differ), used by the splatmap pass.
		/// </summary>
		public void CalculateSplatmapProperties(Terrain terrain, TerrainStamp terrainStamp)
		{
			var terrainData = terrain.terrainData;
			var terrainPosition = terrain.GetPosition();
			var relativePosition = terrainStamp.Position - terrainPosition;
			var terrainSize = terrainData.size;
			var coord = new Vector3(
				relativePosition.x / terrainSize.x,
				relativePosition.y / terrainSize.y,
				relativePosition.z / terrainSize.z
			);

			var alphamapWidth = terrainData.alphamapWidth;
			var alphamapHeight = terrainData.alphamapHeight;
			var heightmapResolution = terrainData.heightmapResolution;
			// Stamp bounds are in heightmap texel units, spaced size / (resolution - 1) apart.
			var conversion = alphamapWidth / (heightmapResolution - 1f);
			var locationInTerrain = new Vector3(coord.x * alphamapWidth, 0, coord.z * alphamapHeight);

			var (minX, minZ, maxX, maxZ) = CalculateStampBounds(terrainStamp);
			minX *= conversion;
			minZ *= conversion;
			maxX *= conversion;
			maxZ *= conversion;

			SplatmapXBase = Mathf.Clamp(Mathf.FloorToInt(locationInTerrain.x + minX), 0, alphamapWidth);
			SplatmapZBase = Mathf.Clamp(Mathf.FloorToInt(locationInTerrain.z + minZ), 0, alphamapHeight);
			var splatmapXEnd = Mathf.Clamp(Mathf.CeilToInt(locationInTerrain.x + maxX), 0, alphamapWidth);
			var splatmapZEnd = Mathf.Clamp(Mathf.CeilToInt(locationInTerrain.z + maxZ), 0, alphamapHeight);
			SplatmapXWidth = splatmapXEnd - SplatmapXBase;
			SplatmapZWidth = splatmapZEnd - SplatmapZBase;
		}

		private (float minX, float minZ, float maxX, float maxZ) CalculateStampBounds(TerrainStamp terrainStamp)
		{
			if (terrainStamp.StampType == StampType.Height3D)
			{
				// Rotation is already baked into the half extents (world-space AABB of the mesh).
				// Pad by a texel so rounding can never clip the edge of the mesh; the raycast
				// in the compute shader decides the actual footprint.
				return (-HalfStampWidth - 1, -HalfStampHeight - 1, HalfStampWidth + 1, HalfStampHeight + 1);
			}

			if (terrainStamp.StampType == StampType.Spline)
			{
				// Splines are rarely centred on the stamp position, so their bounds
				// are asymmetric. Rotation is baked into the sampled points.
				return (splineMinX - 1, splineMinZ - 1, splineMaxX + 1, splineMaxZ + 1);
			}

			// AABB of the rotated stamp rectangle.
			var halfX = Mathf.Abs(CosAngle) * HalfStampWidth + Mathf.Abs(SinAngle) * HalfStampHeight;
			var halfZ = Mathf.Abs(SinAngle) * HalfStampWidth + Mathf.Abs(CosAngle) * HalfStampHeight;
			return (-halfX, -halfZ, halfX, halfZ);
		}
	}
}