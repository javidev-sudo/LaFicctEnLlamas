using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	[Serializable]
	public class TerrainStamp
	{
		[field: SerializeField]
		public string Name { get; set; }

		/// <summary>Disabled stamps are skipped entirely (heights and splats).</summary>
		[field: SerializeField]
		public bool Enabled { get; set; } = true;
		
		[field: SerializeField]
		public Texture2D StampTexture { get; set; }
		
		[field: SerializeField]
		public Mesh StampMesh { get; set; }
		
		/// <summary>
		/// Stamp position. X/Z are world space; Y is relative to the terrain's Y
		/// position (world height = Terrain Y + Position.y), so terrains moved
		/// vertically carry their stamps with them.
		/// </summary>
		[field: SerializeField]
		public Vector3 Position { get; set; }
		
		[field: SerializeField]
		public Vector3 Rotation { get; set; }
		
		[field: SerializeField]
		public Vector3 Scale { get; set; } = new Vector3(1, 1, 1);
		
		[field: SerializeField]
		public bool Additive { get; set; }
		
		[field: SerializeField]
		public Texture2D Mask { get; set; }
		
		[field: SerializeField]
		public AnimationCurve MaskCurve { get; set; } = new();
		
		[field: SerializeField]
		public List<TextureRule> TextureRules { get; set; } = new();

		/// <summary>
		/// Id of the biome whose texture rules this stamp uses; empty means the
		/// stamp uses its own <see cref="TextureRules"/>.
		/// </summary>
		[field: SerializeField]
		public string BiomeId { get; set; } = "";

		// Spline stamp settings (control points are local to the stamp's transform).
		[field: SerializeField]
		public List<Vector3> SplinePoints { get; set; } = new();

		/// <summary>
		/// Per-control-point scale (parallel to <see cref="SplinePoints"/>; missing
		/// entries count as 1). Scales the spline's width, falloff and texture
		/// height through that stretch of the path.
		/// </summary>
		[field: SerializeField]
		public List<float> SplinePointScales { get; set; } = new();

		[field: SerializeField]
		public float SplineWidth { get; set; } = 10f;

		[field: SerializeField]
		public float SplineFalloff { get; set; } = 10f;

		[field: SerializeField]
		public SplineHeightMode SplineHeightMode { get; set; } = SplineHeightMode.Level;

		/// <summary>
		/// Connects the spline's end back to its start, forming a closed loop
		/// (ring roads, crater rims). The height texture tiling and falloff wrap
		/// seamlessly around the loop, and end fading is disabled.
		/// </summary>
		[field: SerializeField]
		public bool SplineClosed { get; set; }

		/// <summary>
		/// World length along the path per repeat of the spline's height texture
		/// (StampTexture). Only used when a texture is assigned.
		/// </summary>
		[field: SerializeField]
		public float SplineRepeatDistance { get; set; } = 100f;

		/// <summary>
		/// How far each repeat of the height texture extends beyond its spacing on
		/// both sides, fading over that distance. Overlapping repeats merge (max),
		/// so large values slide the stamps into each other — up to three times the
		/// repeat distance, where stamp centres nearly touch. 0 gives hard repeats.
		/// </summary>
		[field: SerializeField]
		public float SplineBlendDistance { get; set; } = 25f;

		/// <summary>
		/// Distance over which the height texture fades out at both ends of the
		/// spline so ridges don't stop in a cliff. 0 keeps full height to the ends.
		/// </summary>
		[field: SerializeField]
		public float SplineEndFade { get; set; } = 25f;

		/// <summary>Fixed rotation (degrees) applied to the height texture of every repeat.</summary>
		[field: SerializeField]
		public float SplineTextureRotation { get; set; }

		/// <summary>
		/// Each repeat is additionally rotated by a random angle within ± this many
		/// degrees, breaking up visible repetition.
		/// </summary>
		[field: SerializeField]
		public float SplineRandomRotation { get; set; }

		/// <summary>
		/// Each repeat samples a randomly shifted window of the height texture
		/// (0 = none, 1 = up to half the texture), breaking up visible repetition.
		/// </summary>
		[field: SerializeField, Range(0f, 1f)]
		public float SplineRandomOffset { get; set; }

		/// <summary>
		/// Fraction of the height texture over which heights ease to zero at its
		/// borders, preventing walls at the stamp's edges. Larger = softer edges.
		/// </summary>
		[field: SerializeField, Range(0.005f, 0.5f)]
		public float SplineEdgeSoftness { get; set; } = 0.08f;

		// Splat-only stamp settings.
		[field: SerializeField]
		public SplatShape SplatShape { get; set; } = SplatShape.Circle;

		[field: SerializeField, Range(0f, 1f)]
		public float Strength { get; set; } = 1f;

		// Blend noise for organic edges (splat-only and spline stamps).
		[field: SerializeField, Range(0f, 1f)]
		public float NoiseStrength { get; set; }

		[field: SerializeField]
		public float NoiseScale { get; set; } = 25f;
		
		[field: SerializeField]
		public StampType StampType { get; set; } = StampType.Height2D;

		public List<StampData> StampDatas { get; set; } = new();
		
		public List<Terrain> Terrains { get; set; } = new();
		
		public bool IsDirty { get; set; }

		public TerrainStamp(Texture2D stampTexture)
		{
			StampTexture = stampTexture;
			
			if (stampTexture == null)
			{
				Debug.LogError("No stamp Texture provided to stamp");
				return;
			}
			
			var textureWidth = stampTexture.width;
			var textureHeight = stampTexture.height;
					
			var scaleX = 1 / (textureWidth / 100f);
			var scaleZ = 1 / (textureHeight / 100f);
			var scaleY = scaleZ;
			
			Scale = new Vector3(scaleX, scaleY, scaleZ);

			StampType = StampType.Height2D;
		}
		
		public TerrainStamp(StampType stampType)
		{
			StampType = stampType;
			Scale = new Vector3(1, 1, 1);

			if (stampType == StampType.SplatmapOnly)
			{
				Name = "Splatmap Stamp";
				// Default radial falloff so new splat stamps blend into the surroundings.
				MaskCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
			}
			else if (stampType == StampType.Spline)
			{
				Name = "Spline Stamp";
				// A height-texture amplitude of 1 spans the terrain's entire height
				// range and saturates at the ceiling (flat plateaus, cliff edges);
				// default to a believable fraction instead.
				Scale = new Vector3(1, 0.3f, 1);
				// Cross-section falloff from the road edge outwards.
				MaskCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
				SplinePoints = new List<Vector3>
				{
					new(-50, 0, 0),
					new(0, 0, 0),
					new(50, 0, 0)
				};
				SplinePointScales = new List<float> { 1f, 1f, 1f };
				// Gentle per-repeat variation so height textures don't visibly tile.
				SplineRandomRotation = 30f;
				SplineRandomOffset = 0.15f;
			}
		}

		public TerrainStamp(Mesh stampMesh)
		{
			StampMesh = stampMesh;
			
			if (stampMesh == null)
			{
				Debug.LogError("No stamp mesh provided to stamp");
				return;
			}
			
			var scaleX = 100f;
			var scaleZ = 100f;
			var scaleY = 0.1f;
			
			Scale = new Vector3(scaleX, scaleY, scaleZ);

			StampType = StampType.Height3D;
		}

		/// <summary>
		/// Causes the TerrainStamp to calculate StampData used for modifying the terrain,
		/// this should be called on all stamps before modifying the terrain.
		/// Should pass in all terrains that are going to be modified.
		/// </summary>
		/// <param name="terrains">Terrains that will be used to calculate StampData</param>
		public void CalculateStampPropertiesForTerrains(List<Terrain> terrains)
		{
			Terrains = terrains;
			CalculateStampProperties();
		}
		
		private void CalculateStampProperties()
		{
			StampDatas ??= new List<StampData>();
			
			var stampDatasCount = StampDatas.Count;
			var terrainsCount = Terrains.Count;

			if (stampDatasCount > terrainsCount)
			{
				for (int i = terrainsCount + 1; i < stampDatasCount; i++)
				{
					//remove missing terrain stamp data
					StampDatas.RemoveAt(i);
				}
			}

			for (var index = 0; index < terrainsCount; index++)
			{
				var terrain = Terrains[index];
				if (index >= 0 && index < stampDatasCount)
				{
					var stampData = StampDatas[index];
					stampData.CreateStampData(terrain, this);
				}
				else
				{
					var stampData = new StampData();
					stampData.CreateStampData(terrain, this);
					StampDatas.Add(stampData);
				}
			}
		}


		/// <summary>
		/// Returns the cached per-terrain StampData for the given terrain, creating
		/// (and self-repairing) the cache when the terrain list has changed.
		/// </summary>
		internal StampData GetStampDataForTerrain(Terrain terrain)
		{
			if (Terrains == null || StampDatas == null || Terrains.Count != StampDatas.Count)
			{
				Debug.LogWarning("StampData and Terrains list are mismatched. Recalculating...");
				CalculateStampPropertiesForTerrains(Terrains ?? new List<Terrain>());
			}
			
			for (var i = 0; i < Terrains.Count; i++)
			{
				if (Terrains[i] == terrain)
				{
					return StampDatas[i];
				}
			}
			
			Terrains.Add(terrain);
			var stampData = new StampData();
			stampData.CreateStampData(terrain, this);
			StampDatas.Add(stampData);

			return stampData;
		}

		/// <summary>
		/// True if the stamp has any active texture rules (its own or its biome's).
		/// </summary>
		public bool HasTextureRules()
		{
			return GetActiveTextureRules().Count > 0;
		}

		/// <summary>
		/// The texture rules this stamp actually uses: the linked biome's rules
		/// when a biome is assigned (and still exists), otherwise its own.
		/// </summary>
		public List<TextureRule> GetActiveTextureRules()
		{
			if (!string.IsNullOrEmpty(BiomeId) && TerrainManager.TerrainStampData != null)
			{
				var biome = TerrainManager.TerrainStampData.GetBiome(BiomeId);
				if (biome != null) return biome.TextureRules;
			}
			return TextureRules;
		}

		/// <summary>
		/// Samples the spline control points into a smooth polyline (Catmull-Rom)
		/// and transforms each sample by the given matrix.
		/// </summary>
		public static List<Vector3> SampleSpline(List<Vector3> controlPoints, Matrix4x4 transform, int subdivisionsPerSegment = 8, bool closed = false)
		{
			return SampleSpline(controlPoints, null, transform, subdivisionsPerSegment, closed, out _);
		}

		/// <summary>
		/// Samples the spline control points into a smooth polyline (Catmull-Rom),
		/// transforms each sample by the given matrix, and interpolates the
		/// per-control-point scales along it (missing scales count as 1). Closed
		/// splines wrap the end back to the start.
		/// </summary>
		public static List<Vector3> SampleSpline(
			List<Vector3> controlPoints,
			List<float> pointScales,
			Matrix4x4 transform,
			int subdivisionsPerSegment,
			bool closed,
			out List<float> sampledScales)
		{
			var result = new List<Vector3>();
			sampledScales = new List<float>();
			if (controlPoints == null || controlPoints.Count == 0) return result;

			var count = controlPoints.Count;
			if (count == 1)
			{
				result.Add(transform.MultiplyPoint3x4(controlPoints[0]));
				sampledScales.Add(GetPointScale(pointScales, 0));
				return result;
			}

			closed &= count >= 3;
			var segmentCount = closed ? count : count - 1;

			for (var i = 0; i < segmentCount; i++)
			{
				var i0 = closed ? (i - 1 + count) % count : Mathf.Max(i - 1, 0);
				var i2 = (i + 1) % count;
				var i3 = closed ? (i + 2) % count : Mathf.Min(i + 2, count - 1);

				var p0 = controlPoints[i0];
				var p1 = controlPoints[i];
				var p2 = controlPoints[i2];
				var p3 = controlPoints[i3];

				var s0 = GetPointScale(pointScales, i0);
				var s1 = GetPointScale(pointScales, i);
				var s2 = GetPointScale(pointScales, i2);
				var s3 = GetPointScale(pointScales, i3);

				// Include the final sample on the last segment only (for closed
				// splines it lands exactly back on the first point).
				var steps = i == segmentCount - 1 ? subdivisionsPerSegment + 1 : subdivisionsPerSegment;
				for (var s = 0; s < steps; s++)
				{
					var t = s / (float)subdivisionsPerSegment;
					result.Add(transform.MultiplyPoint3x4(CatmullRom(p0, p1, p2, p3, t)));
					sampledScales.Add(Mathf.Max(CatmullRomScalar(s0, s1, s2, s3, t), 0f));
				}
			}

			return result;
		}

		private static float GetPointScale(List<float> pointScales, int index)
		{
			if (pointScales == null || index < 0 || index >= pointScales.Count) return 1f;
			return Mathf.Max(pointScales[index], 0f);
		}

		private static float CatmullRomScalar(float p0, float p1, float p2, float p3, float t)
		{
			var t2 = t * t;
			var t3 = t2 * t;
			return 0.5f * (
				2f * p1 +
				(p2 - p0) * t +
				(2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
				(-p0 + 3f * p1 - 3f * p2 + p3) * t3);
		}

		private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
		{
			var t2 = t * t;
			var t3 = t2 * t;
			return 0.5f * (
				2f * p1 +
				(p2 - p0) * t +
				(2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
				(-p0 + 3f * p1 - 3f * p2 + p3) * t3);
		}

		/// <summary>
		/// Hash of everything that shapes the stamp's cached height contribution.
		/// Position.y, Scale.y (for 2D stamps) and Additive are excluded — they are
		/// applied in the cheap composite pass, so changing them never forces the
		/// expensive raycast / texture sampling to rerun.
		/// </summary>
		internal int ComputeContributionHash()
		{
			unchecked
			{
				var hash = 17;
				hash = hash * 31 + (int)StampType;
				hash = hash * 31 + Position.x.GetHashCode();
				hash = hash * 31 + Position.z.GetHashCode();
				hash = hash * 31 + Rotation.GetHashCode();
				hash = hash * 31 + Scale.x.GetHashCode();
				hash = hash * 31 + Scale.z.GetHashCode();

				if (StampType == StampType.Height3D)
				{
					// Scale.y is baked into the mesh transform, so it shapes the contribution.
					hash = hash * 31 + Scale.y.GetHashCode();
					hash = hash * 31 + (StampMesh != null ? StampMesh.GetEntityId().GetHashCode() : 0);
				}
				else if (StampType == StampType.Spline)
				{
					// SplineHeightMode is applied in the composite pass, so it is
					// deliberately excluded — switching modes reuses the cache.
					hash = hash * 31 + Scale.y.GetHashCode();
					hash = hash * 31 + SplineWidth.GetHashCode();
					hash = hash * 31 + SplineFalloff.GetHashCode();
					hash = hash * 31 + NoiseStrength.GetHashCode();
					hash = hash * 31 + NoiseScale.GetHashCode();
					hash = hash * 31 + (StampTexture != null ? StampTexture.GetEntityId().GetHashCode() : 0);
					hash = hash * 31 + SplineRepeatDistance.GetHashCode();
					hash = hash * 31 + SplineBlendDistance.GetHashCode();
					hash = hash * 31 + SplineEndFade.GetHashCode();
					hash = hash * 31 + SplineTextureRotation.GetHashCode();
					hash = hash * 31 + SplineRandomRotation.GetHashCode();
					hash = hash * 31 + SplineRandomOffset.GetHashCode();
					hash = hash * 31 + SplineEdgeSoftness.GetHashCode();
					hash = hash * 31 + SplineClosed.GetHashCode();
					if (SplinePoints != null)
					{
						hash = hash * 31 + SplinePoints.Count;
						foreach (var point in SplinePoints)
						{
							hash = hash * 31 + point.GetHashCode();
						}
					}
					if (SplinePointScales != null)
					{
						hash = hash * 31 + SplinePointScales.Count;
						foreach (var scale in SplinePointScales)
						{
							hash = hash * 31 + scale.GetHashCode();
						}
					}
				}
				else if (StampType == StampType.SplatmapOnly)
				{
					hash = hash * 31 + (int)SplatShape;
					hash = hash * 31 + Strength.GetHashCode();
					hash = hash * 31 + NoiseStrength.GetHashCode();
					hash = hash * 31 + NoiseScale.GetHashCode();
				}
				else
				{
					hash = hash * 31 + (StampTexture != null ? StampTexture.GetEntityId().GetHashCode() : 0);
				}

				hash = hash * 31 + (Mask != null ? Mask.GetEntityId().GetHashCode() : 0);

				if (MaskCurve != null)
				{
					var keys = MaskCurve.keys;
					hash = hash * 31 + keys.Length;
					foreach (var key in keys)
					{
						hash = hash * 31 + key.time.GetHashCode();
						hash = hash * 31 + key.value.GetHashCode();
						hash = hash * 31 + key.inTangent.GetHashCode();
						hash = hash * 31 + key.outTangent.GetHashCode();
					}
				}

				return hash;
			}
		}
	}
}