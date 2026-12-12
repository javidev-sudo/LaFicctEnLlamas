using System.Collections.Generic;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	[CreateAssetMenu(fileName = "Terrain Stamp Data", menuName = "CookieJarTools/TerrainMolder/Terrain Stamp Data")]
	public class SceneTerrainStampData : ScriptableObject, ISerializationCallbackReceiver
	{
		// Bumped whenever old serialized data needs migrating on load.
		private const int CURRENT_DATA_VERSION = 2;

		[SerializeField, HideInInspector]
		private int dataVersion;

		[field: SerializeField]
		public List<TerrainStamp> Stamps { get; set; } = new();

		[field: SerializeField]
		public TerrainLayerData TerrainLayerData { get; set; }

		[field: SerializeField]
		public List<Biome> Biomes { get; set; } = new();

		/// <summary>
		/// Height in metres (above the terrain object) the terrain rests at before
		/// any stamps are applied. Stamps build on top of this base level, and
		/// resets return the terrain to it instead of flattening to zero. This
		/// consumes part of the terrain's height range; to move the whole terrain
		/// in the world use <see cref="TerrainYPosition"/> instead.
		/// </summary>
		[field: SerializeField]
		public float BaseHeight { get; set; }

		/// <summary>
		/// World Y position applied to the terrain objects themselves when
		/// <see cref="ManageTerrainYPosition"/> is enabled. Unlike
		/// <see cref="BaseHeight"/> this moves the whole terrain (and everything
		/// stamped onto it) without consuming any of the terrain's height range.
		/// </summary>
		[field: SerializeField]
		public float TerrainYPosition { get; set; }

		/// <summary>
		/// True once the user has set <see cref="TerrainYPosition"/> through the
		/// tool; until then terrain objects are left wherever the user placed them.
		/// </summary>
		[field: SerializeField]
		public bool ManageTerrainYPosition { get; set; }

		[field: SerializeField]
		public bool LiveStampUpdates { get; set; } = true;

		[field: SerializeField]
		public bool LiveFieldUpdates { get; set; } = false;

		/// <summary>
		/// Minimum time between live terrain rebuilds while dragging, in milliseconds.
		/// 0 rebuilds every editor tick.
		/// </summary>
		[field: SerializeField]
		public int LiveUpdateIntervalMs { get; set; } = 50;
		
		/// <summary>
		/// Will update the TerrainLayerData and the Terrain Layers for all Terrains passed in.
		/// </summary>
		/// <param name="terrains">Terrains to be updated</param>
		public void UpdateTerrainLayers(List<Terrain> terrains)
		{
			TerrainLayerData.UpdateTerrainLayersMap(terrains);
		}

		public void OnBeforeSerialize()
		{
			dataVersion = CURRENT_DATA_VERSION;
		}

		public void OnAfterDeserialize()
		{
			// Assets saved before stamps had an Enabled toggle deserialize it as
			// false; switch everything on for them so old data loads unchanged.
			if (dataVersion < 2 && Stamps != null)
			{
				foreach (var stamp in Stamps)
				{
					if (stamp != null)
					{
						stamp.Enabled = true;
					}
				}
			}
		}

		/// <summary>
		/// Returns the biome with the given id, or null.
		/// </summary>
		public Biome GetBiome(string id)
		{
			if (string.IsNullOrEmpty(id)) return null;

			foreach (var biome in Biomes)
			{
				if (biome != null && biome.Id == id) return biome;
			}
			return null;
		}
	}
}