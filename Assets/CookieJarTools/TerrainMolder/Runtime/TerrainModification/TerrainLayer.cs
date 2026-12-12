using System;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	[Serializable]
	public class TerrainLayer
	{
		[field: SerializeField]
		public string Name { get; set; }
		
		[field: SerializeField]
		public Texture2D DiffuseTexture { get; set; }
		
		[field: SerializeField]
		public Texture2D NormalMapTexture { get; set; }
		
		[field: SerializeField]
		public Texture2D MaskMapTexture { get; set; }
		
		[field: SerializeField]
		public Color Specular { get; set; }
		
		[field: SerializeField]
		public float Metallic { get; set; }
		
		[field: SerializeField]
		public float Smoothness { get; set; }

		public TerrainLayer(Texture2D diffuseTexture)
		{
			DiffuseTexture = diffuseTexture;
		}
	}
}