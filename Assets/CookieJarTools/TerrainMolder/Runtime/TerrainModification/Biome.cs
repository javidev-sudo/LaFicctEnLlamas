using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	/// <summary>
	/// A named, reusable set of texture rules. Stamps can reference a biome
	/// instead of carrying their own rules, so many stamps share one definition.
	/// </summary>
	[Serializable]
	public class Biome
	{
		[field: SerializeField]
		public string Name { get; set; } = "New Biome";

		/// <summary>
		/// Stable identifier stamps link against, so renaming or reordering
		/// biomes never breaks the link.
		/// </summary>
		[field: SerializeField]
		public string Id { get; set; } = "";

		[field: SerializeField]
		public List<TextureRule> TextureRules { get; set; } = new();

		public Biome()
		{
		}

		public Biome(string name)
		{
			Name = name;
			Id = Guid.NewGuid().ToString("N");
		}
	}
}
