using System.Collections.Generic;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	internal static class ExportTerrainHeightmap
	{
		/// <summary>
		/// Exports a grayscale heightmap texture for the given terrains.
		/// </summary>
		/// <param name="terrains">An array of Terrain objects.</param>
		/// <param name="textureSize">The desired width and height of the resulting texture.</param>
		/// <returns>A Texture2D containing the normalized heightmap, or null if no terrains were provided.</returns>
		public static Texture2D ExportHeightmapTexture(IList<Terrain> terrains, int textureSize)
		{
			if (terrains == null || terrains.Count == 0)
			{
				Debug.LogWarning("No terrains provided for heightmap export.");
				return null;
			}

			var firstTerrain = terrains[0];
			var min = firstTerrain.transform.position;
			var max = firstTerrain.transform.position + firstTerrain.terrainData.size;
			foreach (var terrain in terrains)
			{
				var tMin = terrain.transform.position;
				var tMax = terrain.transform.position + terrain.terrainData.size;
				min = Vector3.Min(min, tMin);
				max = Vector3.Max(max, tMax);
			}

			var heightmapTexture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);

			for (var y = 0; y < textureSize; y++)
			{
				for (var x = 0; x < textureSize; x++)
				{
					var u = (float)x / (textureSize - 1);
					var v = (float)y / (textureSize - 1);

					var worldX = Mathf.Lerp(min.x, max.x, u);
					var worldZ = Mathf.Lerp(min.z, max.z, v);
					var worldPos = new Vector3(worldX, 0f, worldZ);

					var normalizedHeight = 0f;

					foreach (var terrain in terrains)
					{
						var tPos = terrain.transform.position;
						var tSize = terrain.terrainData.size;
						if (worldX >= tPos.x && worldX <= tPos.x + tSize.x &&
							worldZ >= tPos.z && worldZ <= tPos.z + tSize.z)
						{
							var worldHeight = terrain.SampleHeight(worldPos);
							normalizedHeight = worldHeight / tSize.y;
							break;
						}
					}

					var heightColor = new Color(normalizedHeight, normalizedHeight, normalizedHeight, 1f);
					heightmapTexture.SetPixel(x, y, heightColor);
				}
			}

			heightmapTexture.Apply();
			return heightmapTexture;
		}
	}
}
