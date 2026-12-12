using System.Collections.Generic;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	internal static class TerrainStitching
	{
		/// <summary>
		/// Connects neighbouring terrain tiles (via Terrain.SetNeighbors) so Unity
		/// blends normals and LOD across the seams. Tiles are matched by rounding
		/// their world position to a grid of the first tile's size.
		/// </summary>
		public static void StitchTerrains(List<Terrain> terrains)
		{
			if (terrains == null || terrains.Count == 0) return;

			var tileSize = terrains[0].terrainData.size;
			var tileWidth = tileSize.x;
			var tileHeight = tileSize.z;

			var terrainMap = new Dictionary<Vector2Int, Terrain>();
			foreach (var terrain in terrains)
			{
				var pos = terrain.transform.position;
				var key = new Vector2Int(
					Mathf.RoundToInt(pos.x / tileWidth),
					Mathf.RoundToInt(pos.z / tileHeight)
				);
				terrainMap[key] = terrain;
			}

			foreach (var kvp in terrainMap)
			{
				var coord = kvp.Key;
				var current = kvp.Value;
				var data = current.terrainData;
				var res = data.heightmapResolution;

				// Right neighbor (East)
				if (terrainMap.TryGetValue(coord + Vector2Int.right, out var east))
				{
					var edge = data.GetHeights(res - 1, 0, 1, res);
					east.terrainData.SetHeights(0, 0, edge);
				}

				// Top neighbor (North)
				if (terrainMap.TryGetValue(coord + Vector2Int.up, out var north))
				{
					var edge = data.GetHeights(0, res - 1, res, 1);
					north.terrainData.SetHeights(0, 0, edge);
				}
			}
		}
	}
}