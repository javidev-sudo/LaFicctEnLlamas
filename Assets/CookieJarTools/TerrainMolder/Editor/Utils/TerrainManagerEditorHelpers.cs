using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System;
using UnityEditor;
using UnityEngine;

namespace CookieJar.Editor.Utils
{
	public class TerrainManagerEditorHelpers
	{
		public static T CreateScriptableObject<T>(string filePath) where T : ScriptableObject
		{
			var projectPath = Application.dataPath;
			projectPath = projectPath.Replace("Assets", "");
			filePath = filePath.Replace(projectPath, "");
			
			var asset = ScriptableObject.CreateInstance<T>();
			AssetDatabase.CreateAsset(asset, filePath);
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();

			return asset;
		}

		/// <summary>
		/// Marks the loaded stamp data asset dirty and saves it to disk.
		/// </summary>
		public static void SaveTerrainStampData()
		{
			if (TerrainManager.TerrainStampData == null) return;
			
			EditorUtility.SetDirty(TerrainManager.TerrainStampData);
			AssetDatabase.SaveAssets();
		}
		
		/// <summary>
		/// Saves the stamp data, releases every cached layer texture and resets the
		/// TerrainManager back to its unloaded state. Called when the window closes
		/// or a different stamp data asset is loaded.
		/// </summary>
		public static void Dispose()
		{
			SaveTerrainStampData();
			
			foreach (var terrainLayer in TerrainManager.Layers)
			{
				foreach (var layer in terrainLayer.Value)
				{
					layer.Dispose();
				}
			}
			
			TerrainManager.CurrentStampIndex = -1;
			TerrainManager.Layers.Clear();
			TerrainManager.CurrentHeightmapResolution = 0;
			TerrainManager.Source = null;
			TerrainManager.IsUpdating = false;
			TerrainManager.TerrainStampData = null;
		}
		
		/// <summary>
		/// Opens the asset picker filtered to SceneTerrainStampData assets.
		/// </summary>
		public static void LoadSceneTerrainStampData(Action<SceneTerrainStampData> onSelected)
		{
			AssetBrowser.ShowAssetBrowser<SceneTerrainStampData>(onSelected);
		}
	}
}