using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	[Serializable]
	public class TerrainLayerData
	{
		[field: SerializeField]
		public List<TerrainLayer> TerrainLayers { get; set; } = new();

		/// <summary>
		/// Will update the TerrainLayerData and the Terrain Layers for all Terrains passed in.
		/// </summary>
		/// <param name="terrains">Terrains to be updated</param>
		public void UpdateTerrainLayersMap(List<Terrain> terrains)
		{
			if (terrains.Count <= 0) return;

			if (!IsTerrainLayerDifferent(terrains)) return;
			
			var folderPath = CreateTerrainMolderAssetsFolderIfNotExists(terrains[0]);
				
			UpdateTerrainsLayerMaps(terrains, folderPath);
		}

		private void UpdateTerrainsLayerMaps(List<Terrain> terrains, string folderPath)
		{
			var terrainLayersUsed = GetUsedTerrainLayers();
			var newTerrainLayers = new UnityEngine.TerrainLayer[terrainLayersUsed.Length];

			for (var i = 0; i < terrainLayersUsed.Length; i++)
			{
				newTerrainLayers[i] = new UnityEngine.TerrainLayer
				{
					diffuseTexture = terrainLayersUsed[i].DiffuseTexture,
					normalMapTexture = terrainLayersUsed[i].NormalMapTexture,
					maskMapTexture = terrainLayersUsed[i].MaskMapTexture
				};

#if UNITY_EDITOR
				// In the editor the layers are saved as assets next to the terrain;
				// at runtime they live in memory for the session.
				var layerPath = Path.Combine(folderPath, $"Terrain_Layer_{i}.asset");
				UnityEditor.AssetDatabase.CreateAsset(newTerrainLayers[i], layerPath);
#endif
			}

			foreach (var terrain in terrains)
			{
				var terrainData = terrain.terrainData;
				terrainData.terrainLayers = newTerrainLayers;
#if UNITY_EDITOR
				UnityEditor.EditorUtility.SetDirty(terrainData);
#endif
			}

#if UNITY_EDITOR
			UnityEditor.AssetDatabase.SaveAssets();
#endif
		}

		/// <summary>
		/// Returns all TerrainLayers that have a diffuseTexture. (all TerrainLayers should have one)
		/// </summary>
		/// <returns></returns>
		public TerrainLayer[] GetUsedTerrainLayers()
		{
			return TerrainLayers.Where(layer => layer != null && layer.DiffuseTexture != null).ToArray();
		}

		/// <summary>
		/// Returns how many TerrainLayers have a diffuse texture assigned.
		/// </summary>
		public int GetUsedTerrainLayersCount()
		{
			return GetUsedTerrainLayers().Count();
		}

		private string CreateTerrainMolderAssetsFolderIfNotExists(Terrain terrain)
		{
#if UNITY_EDITOR
			var terrainData = terrain.terrainData;
			var terrainAssetPath = UnityEditor.AssetDatabase.GetAssetPath(terrainData);
			var terrainName = terrainData.name;
			var directory = Path.GetDirectoryName(terrainAssetPath);
			var folderPath = Path.Combine(directory, $"{terrainName}_stamper_assets");

			if (!UnityEditor.AssetDatabase.IsValidFolder(folderPath))
				UnityEditor.AssetDatabase.CreateFolder(directory, $"{terrainName}_stamper_assets");
			
			return folderPath;
#else
			return "";
#endif
		}

		/// <summary>
		/// Returns True if any Terrains passed in have different TerrainLayers to the TerrainLayerData. 
		/// </summary>
		/// <param name="terrains"></param>
		/// <returns></returns>
		public bool IsTerrainLayerDifferent(List<Terrain> terrains)
		{
			foreach (var terrain in terrains)
			{
				var terrainData = terrain.terrainData;
				var layers = terrainData.terrainLayers;
				
				if (layers.Any(layer => layer == null)) return true; 
				
				var terrainLayersUsed = GetUsedTerrainLayers();

				if (terrainLayersUsed.Count() != layers.Count()) return true;
				
				for (var i = 0; i < layers.Length; i++)
				{
					var layer = layers[i];
					// Deleted terrain layer assets leave null entries on the terrain;
					// treat that as different so the layer map gets rebuilt.
					if (layer == null) return true;

					var terrainLayer = terrainLayersUsed[i];

					if (!Equals(layer.diffuseTexture, terrainLayer.DiffuseTexture)) return true;
					if (!Equals(layer.normalMapTexture, terrainLayer.NormalMapTexture)) return true;
					if (!Equals(layer.maskMapTexture, terrainLayer.MaskMapTexture)) return true;
					if (!Equals(layer.specular, terrainLayer.Specular)) return true;
					if (!Equals(layer.metallic, terrainLayer.Metallic)) return true;
					if (!Equals(layer.smoothness, terrainLayer.Smoothness)) return true;
				}
			}
			
			return false;
		}

		/// <summary>
		/// Returns true if the current TerrainLayerData has any layers.
		/// </summary>
		/// <returns></returns>
		public bool HasLayers()
		{
			return TerrainLayers.Count > 0;
		}
	}
}