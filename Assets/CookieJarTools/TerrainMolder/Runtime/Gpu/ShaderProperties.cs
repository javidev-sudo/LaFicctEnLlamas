using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.Gpu
{
	internal static class ShaderProperties
	{
		public static readonly int Rules = Shader.PropertyToID("_TextureRules");
		public static readonly int TextureRuleCount = Shader.PropertyToID("_TextureRuleCount");
		public static readonly int TotalLayersCount = Shader.PropertyToID("_TotalLayersCount");
		public static readonly int Buffer = Shader.PropertyToID("_KeyframeBuffer");
		public static readonly int Count = Shader.PropertyToID("_CurveCount");
		public static readonly int Counts = Shader.PropertyToID("_KeyframeCounts");
		public static readonly int Widths = Shader.PropertyToID("_MaskWidths");
		public static readonly int Heights = Shader.PropertyToID("_MaskHeights");
		public static readonly int MaskCount = Shader.PropertyToID("_MaskCount");
		public static readonly int MaskTextures = Shader.PropertyToID("_MaskTextures");
		public static readonly int SplatMapBlendValuesID = Shader.PropertyToID("_SplatmapBlendValues");
		public static readonly int TerrainHeightmapID = Shader.PropertyToID("_TerrainHeightmap");
		public static readonly int AlphaMapWidthID = Shader.PropertyToID("_AlphaMapWidth");
		public static readonly int StampTextureID = Shader.PropertyToID("_StampTexture");
		public static readonly int StampPositionID = Shader.PropertyToID("_StampPosition");
		public static readonly int StampSizeID = Shader.PropertyToID("_StampSize");
		public static readonly int HeightOffsetID = Shader.PropertyToID("_HeightOffset");
		public static readonly int AdditiveID = Shader.PropertyToID("_Additive");
		public static readonly int StampYScaleID = Shader.PropertyToID("_StampYScale");
		public static readonly int InvXRelativeID = Shader.PropertyToID("_InvXRelative");
		public static readonly int InvZRelativeID = Shader.PropertyToID("_InvZRelative");
		public static readonly int XUnRotatedID = Shader.PropertyToID("_XUnRotated");
		public static readonly int ZUnRotatedID = Shader.PropertyToID("_ZUnRotated");
		public static readonly int XBaseID = Shader.PropertyToID("_XBase");
		public static readonly int ZBaseID = Shader.PropertyToID("_ZBase");
		public static readonly int TextureWidthID = Shader.PropertyToID("_TextureWidth");
		public static readonly int TextureHeightID = Shader.PropertyToID("_TextureHeight");
		public static readonly int HalfTextureWidthID = Shader.PropertyToID("_HalfTextureWidth");
		public static readonly int HalfTextureHeightID = Shader.PropertyToID("_HalfTextureHeight");
		public static readonly int HalfTextureWidthScaledID = Shader.PropertyToID("_HalfTextureWidthScaled");
		public static readonly int HalfTextureHeightScaledID = Shader.PropertyToID("_HalfTextureHeightScaled");
		public static readonly int CosAngleID = Shader.PropertyToID("_CosAngle");
		public static readonly int SinAngleID = Shader.PropertyToID("_SinAngle");
		public static readonly int ChunkOffsetID = Shader.PropertyToID("_ChunkOffset");
		public static readonly int HeightmapResolutionID = Shader.PropertyToID("_HeightmapResolution");
		public static readonly int AlphamapTexturesID = Shader.PropertyToID("_AlphamapTextures");
		public static readonly int HeightmapScaleYID = Shader.PropertyToID("_heightmapScaleY");
		public static readonly int AlphaMapHeightID = Shader.PropertyToID("_AlphaMapHeight");
		public static readonly int AlphaMapXBaseID = Shader.PropertyToID("_AlphaMapXBase");
		public static readonly int AlphaMapZBaseID = Shader.PropertyToID("_AlphaMapZBase");
		public static readonly int AlphaMapLayersID = Shader.PropertyToID("_AlphaMapLayers");
		public static readonly int StampTypeID = Shader.PropertyToID("_StampType");
		public static readonly int MeshVertices = Shader.PropertyToID("_MeshVertices");
		public static readonly int MeshIndices = Shader.PropertyToID("_MeshIndices");
		public static readonly int TriangleCount = Shader.PropertyToID("_TriangleCount");
		public static readonly int MeshBaseY = Shader.PropertyToID("_MeshBaseY");
		public static readonly int MeshHeightRange = Shader.PropertyToID("_MeshHeightRange");
		public static readonly int MeshInverseTransform = Shader.PropertyToID("_MeshInverseTransform");
		public static readonly int LocalRayDir = Shader.PropertyToID("_LocalRayDir");
		public static readonly int MeshBoundsMin = Shader.PropertyToID("_MeshBoundsMin");
		public static readonly int MeshBoundsMax = Shader.PropertyToID("_MeshBoundsMax");
		public static readonly int HeightmapScale = Shader.PropertyToID("_HeightmapScale");
		public static readonly int TerrainPosition = Shader.PropertyToID("_TerrainPosition");
		public static readonly int StampContributionRW = Shader.PropertyToID("_StampContributionRW");
		public static readonly int StampContribution = Shader.PropertyToID("_StampContribution");
		public static readonly int WriteBlendValues = Shader.PropertyToID("_WriteBlendValues");
		public static readonly int SplinePoints = Shader.PropertyToID("_SplinePoints");
		public static readonly int SplinePointCount = Shader.PropertyToID("_SplinePointCount");
		public static readonly int SplineHalfWidth = Shader.PropertyToID("_SplineHalfWidth");
		public static readonly int SplineFalloff = Shader.PropertyToID("_SplineFalloff");
		public static readonly int SplineHeightModeId = Shader.PropertyToID("_SplineHeightMode");
		public static readonly int SplineDistances = Shader.PropertyToID("_SplineDistances");
		public static readonly int SplineTotalLength = Shader.PropertyToID("_SplineTotalLength");
		public static readonly int SplineUseTexture = Shader.PropertyToID("_SplineUseTexture");
		public static readonly int SplineRepeatDistance = Shader.PropertyToID("_SplineRepeatDistance");
		public static readonly int SplineBlendDistance = Shader.PropertyToID("_SplineBlendDistance");
		public static readonly int SplineEndFade = Shader.PropertyToID("_SplineEndFade");
		public static readonly int SplineTextureRotation = Shader.PropertyToID("_SplineTextureRotation");
		public static readonly int SplineRandomRotation = Shader.PropertyToID("_SplineRandomRotation");
		public static readonly int SplineRandomOffset = Shader.PropertyToID("_SplineRandomOffset");
		public static readonly int SplineEdgeSoftness = Shader.PropertyToID("_SplineEdgeSoftness");
		public static readonly int SplineScales = Shader.PropertyToID("_SplineScales");
		public static readonly int SplineClosedId = Shader.PropertyToID("_SplineClosed");
		public static readonly int SplineRepeatCount = Shader.PropertyToID("_SplineRepeatCount");
		public static readonly int TerrainSizeY = Shader.PropertyToID("_TerrainSizeY");
		public static readonly int SplatShapeId = Shader.PropertyToID("_SplatShape");
		public static readonly int AlphaToHeightScale = Shader.PropertyToID("_AlphaToHeightScale");
		public static readonly int HeightRegionSize = Shader.PropertyToID("_HeightRegionSize");
		public static readonly int SplatStrength = Shader.PropertyToID("_SplatStrength");
		public static readonly int NoiseStrength = Shader.PropertyToID("_NoiseStrength");
		public static readonly int NoiseScale = Shader.PropertyToID("_NoiseScale");
		public static readonly int[] SplatmapIds =
		{
			Shader.PropertyToID("_Splatmap0"),
			Shader.PropertyToID("_Splatmap1"),
			Shader.PropertyToID("_Splatmap2"),
			Shader.PropertyToID("_Splatmap3")
		};
	}
}