using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.Gpu
{
	/// <summary>
	/// Data container for modified splatmap information.
	/// </summary>
	public struct ModifiedSplatmapData
	{
		public RectInt SourceRegion { get; }  // The region of the splatmap that was modified.
		public Vector2Int Destination { get; }  // The destination offset in the terrain splatmap.
		public RenderTexture[] SplatmapRenderTextures { get; }  // The RenderTextures used for each splatmap layer.

		public ModifiedSplatmapData(RectInt sourceRegion, Vector2Int destination, RenderTexture[] splatmapRenderTextures)
		{
			SourceRegion = sourceRegion;
			Destination = destination;
			SplatmapRenderTextures = splatmapRenderTextures;
		}
	}
}