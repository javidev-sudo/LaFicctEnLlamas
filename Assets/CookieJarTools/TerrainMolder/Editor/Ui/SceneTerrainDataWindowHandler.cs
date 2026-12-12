using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Editor.Ui
{
	internal static class SceneTerrainDataWindowHandler
	{
		/// <summary>
		/// Opens the Terrain Molder window when a SceneTerrainStampData asset is
		/// double clicked in the project view.
		/// </summary>
		[OnOpenAsset]
		public static bool OpenStamperWindow(EntityId entityId, int line)
		{
			var obj = EditorUtility.EntityIdToObject(entityId);

			if (obj is not SceneTerrainStampData sceneTerrainStampData) return false;

			TerrainMolderWindow.LoadSceneTerrainStampData(sceneTerrainStampData);
			return true;
		}
	}
}
