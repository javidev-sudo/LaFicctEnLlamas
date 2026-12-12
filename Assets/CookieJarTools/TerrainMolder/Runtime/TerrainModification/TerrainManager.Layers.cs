using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	public static partial class TerrainManager
	{
		private static readonly Dictionary<Terrain, List<TerrainStampLayer>> layers = new();

		public static Dictionary<Terrain, List<TerrainStampLayer>> Layers => layers;

		private static void InitializeTerrainLayers(Terrain terrain, TerrainStampLayer initialStampLayer)
		{
			if (!Layers.TryGetValue(terrain, out var terrainLayers))
			{
				Layers[terrain] = new List<TerrainStampLayer>
				{
					initialStampLayer
				};
			}
			else if (terrainLayers.Count <= 0)
			{
				terrainLayers.Add(initialStampLayer);
			}
			else
			{
				terrainLayers[0] = initialStampLayer;
			}
		}

		private static TerrainStampLayer GetOrCreateLayer(Terrain terrain, int stampIndex)
		{
			TerrainStampLayer stampLayer;
			var index = stampIndex + 1;
			if (!Layers.TryGetValue(terrain, out var terrainLayers))
			{
				throw new Exception("Terrain Layers not initialized");
			}

			if (index < terrainLayers.Count)
			{
				stampLayer = terrainLayers[index];
			}
			else
			{
				terrainLayers.Add(stampLayer = new TerrainStampLayer());
			}

			return stampLayer;
		}
		
		private static void ApplyExistingLayers(List<Terrain> terrains)
		{
			for (var i = 0; i <= CurrentStampIndex; i++)
			{
				foreach (var terrain in terrains)
				{
					if (!Layers.TryGetValue(terrain, out var terrainLayer))
					{
						continue;
					}

					if (i >= terrainLayer.Count) continue;
					terrainLayer[i].SetTerrainLayer(terrain);
				}
			}
		}

		private static bool AnyNewTerrains(List<Terrain> terrains)
		{
			foreach (var terrain in terrains)
			{
				if (!Layers.ContainsKey(terrain))
				{
					return true;
				}
			}
			
			return false;
		}
	}
}