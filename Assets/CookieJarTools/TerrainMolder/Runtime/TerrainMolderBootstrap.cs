using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime
{
	/// <summary>
	/// Scene component that makes Terrain Molder work in player builds: it keeps the
	/// compute shaders and stamp data referenced (so they are included in the build),
	/// initializes <see cref="TerrainMolderApi"/> on Awake, and optionally applies
	/// all stamps on Start.
	///
	/// The shader references are filled in automatically when the component is added
	/// in the editor.
	/// </summary>
	[AddComponentMenu("CookieJar Tools/Terrain Molder Bootstrap")]
	public class TerrainMolderBootstrap : MonoBehaviour
	{
		[SerializeField]
		private ComputeShader heightmapComputeShader;

		[SerializeField]
		private ComputeShader splatmapComputeShader;

		[SerializeField]
		private SceneTerrainStampData terrainStampData;

		[Tooltip("Apply all stamps to the scene's terrains when the scene starts.")]
		[SerializeField]
		private bool applyStampsOnStart = true;

		private void Awake()
		{
			TerrainMolderApi.Initialize(heightmapComputeShader, splatmapComputeShader, terrainStampData);
		}

		private async void Start()
		{
			if (applyStampsOnStart && TerrainMolderApi.IsInitialized)
			{
				await TerrainMolderApi.ApplyAllStampsAsync();
			}
		}

#if UNITY_EDITOR
		private void Reset()
		{
			heightmapComputeShader = FindComputeShader("HeightmapModifier");
			splatmapComputeShader = FindComputeShader("SplatmapModifer") ?? FindComputeShader("SplatmapModifier");
		}

		private static ComputeShader FindComputeShader(string shaderName)
		{
			foreach (var guid in UnityEditor.AssetDatabase.FindAssets($"t:ComputeShader {shaderName}"))
			{
				var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
				var shader = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>(path);
				if (shader != null) return shader;
			}
			return null;
		}
#endif
	}
}
