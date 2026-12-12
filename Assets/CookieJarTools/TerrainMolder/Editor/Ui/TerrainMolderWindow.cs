using CookieJar.Editor.Utils;
using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using CookieJarTools.TerrainMolder.Runtime.Gpu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookieJarTools.TerrainMolder.Editor.Ui
{
	internal partial class TerrainMolderWindow : EditorWindow
	{
		[SerializeField]
		private ComputeShader heightmapComputeShader;
		[SerializeField]
		private ComputeShader splatmapComputeShader;
		
		/// <summary>
		/// Opens the Terrain Molder window, replacing any already open instance.
		/// </summary>
		[MenuItem("Window/CookieJarTools/Terrain Molder")]
		internal static void OpenWindow()
		{
			if (HasOpenInstances<TerrainMolderWindow>())
			{
				var openWindow = GetWindow<TerrainMolderWindow>();
				openWindow.Close();
			}
			var window = GetWindow<TerrainMolderWindow>();
			window.titleContent = new GUIContent("Terrain Molder");
			window.minSize = new Vector2(700, 300);
			window.Show();
		}

		/// <summary>
		/// Opens the window (if needed) and loads the given stamp data asset into it.
		/// </summary>
		public static void LoadSceneTerrainStampData(SceneTerrainStampData sceneTerrainStampData)
		{
			if (HasOpenInstances<TerrainMolderWindow>())
			{
				var openWindow = GetWindow<TerrainMolderWindow>();
				openWindow.BuildUi(sceneTerrainStampData);
				return;
			}
			var window = GetWindow<TerrainMolderWindow>();
			window.titleContent = new GUIContent("Terrain Molder");
			window.minSize = new Vector2(700, 300);
			window.Show();
			window.BuildUi(sceneTerrainStampData);
		}
		
		private void OnEnable()
		{
			HeightMapModifier.SetHeightmapComputeShader(heightmapComputeShader);
			SplatmapModifier.SetSplatmapComputeShader(splatmapComputeShader);
			
			BuildIntroUi();
			
			SceneView.duringSceneGui += OnSceneGUI;
			EditorSceneManager.sceneOpened += HandleSceneChange;
			EditorApplication.hierarchyChanged += MarkTerrainsCacheDirty;
		}
		
		private void HandleSceneChange(Scene scene, OpenSceneMode mode)
		{
			if (mode == OpenSceneMode.Single)
			{
				BuildIntroUi();
			}
		}

		private void OnDisable()
		{
			SceneView.duringSceneGui -= OnSceneGUI;
			EditorSceneManager.sceneOpened -= HandleSceneChange;
			EditorApplication.hierarchyChanged -= MarkTerrainsCacheDirty;
			TerrainManagerEditorHelpers.Dispose();
		}
	}
}

