using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Editor.Ui
{
	internal partial class TerrainMolderWindow
	{
		private bool HasControl => GUIUtility.hotControl != 0;

		private double lastLiveUpdateTime;
		private bool pendingFullUpdate;

		private async Task UpdateStamp(TerrainStamp stamp, List<Terrain> terrains)
		{
			var sceneTerrainStampData = TerrainManager.TerrainStampData;
			if (sceneTerrainStampData == null) return;

			if (HasControl)
			{
				// Mid-drag: only rebuild in live mode, throttled to the configured
				// interval, and heightmap-only — the splatmap pass runs once on release.
				if (!stamp.IsDirty || !sceneTerrainStampData.LiveStampUpdates) return;

				var interval = sceneTerrainStampData.LiveUpdateIntervalMs / 1000.0;
				if (EditorApplication.timeSinceStartup - lastLiveUpdateTime < interval) return;
				lastLiveUpdateTime = EditorApplication.timeSinceStartup;

				pendingFullUpdate = true;
				await TerrainManager.UpdateTerrainHeights(terrains, updateSplatmaps: false);
			}
			else if (stamp.IsDirty || pendingFullUpdate)
			{
				if (TerrainManager.IsUpdating)
				{
					TerrainManager.CancelCurrentModification();
					return;
				}

				// Full-quality pass: heightmaps and splatmaps. Also finalizes a live
				// drag that only ran heightmap-only updates.
				pendingFullUpdate = false;
				stamp.IsDirty = true;
				await TerrainManager.UpdateTerrainHeights(terrains);
			}
		}
	}
}
