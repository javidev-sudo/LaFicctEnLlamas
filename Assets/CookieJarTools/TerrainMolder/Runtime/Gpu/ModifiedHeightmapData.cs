using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.Gpu
{
	/// <summary>
	/// Data container for modified heightmap information.
	/// </summary>
	public struct ModifiedHeightmapData
	{
		public RectInt SourceRegion { get; }  // The region of the heightmap that was modified.
		public Vector2Int Destination { get; }  // The destination offset in the terrain heightmap.
		public RenderTexture HeightmapTexture { get; }  // The RenderTexture that was used to compute the new heights.

		public ModifiedHeightmapData(RectInt sourceRegion, Vector2Int destination, RenderTexture heightmapTexture)
		{
			SourceRegion = sourceRegion;
			Destination = destination;
			HeightmapTexture = heightmapTexture;
		}
	}

}