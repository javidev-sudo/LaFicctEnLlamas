namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	public enum StampType
	{
		Height2D,
		Height3D,
		SplatmapOnly,
		TerrainAssets,
		Spline
	}

	public enum SplineHeightMode
	{
		/// <summary>Pull the terrain to the spline height — carves and fills (roads).</summary>
		Level,
		/// <summary>Offset the existing terrain by the spline height (ridges, trenches).</summary>
		Additive,
		/// <summary>Only raise terrain up to the spline height (embankments, causeways).</summary>
		RaiseOnly,
		/// <summary>Only lower terrain down to the spline height (riverbeds, canyons).</summary>
		LowerOnly
	}

	public enum SplatShape
	{
		Circle,
		Rectangle
	}
}