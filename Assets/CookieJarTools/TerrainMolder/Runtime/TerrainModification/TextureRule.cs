using System;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Runtime.TerrainModification
{
	[Serializable]
	public class TextureRule
	{
		[field: SerializeField]
		public int Channel { get; set; } = -1;
		
		[field: SerializeField]
		public float MinHeight { get; set; }
		
		[field: SerializeField]
		public float MaxHeight { get; set; }
		
		[field: SerializeField]
		public TextureBlendMode BlendMode { get; set; }
		
		[field: SerializeField]
		public AnimationCurve TextureBlendMask { get; set; }
		
		[field: SerializeField]
		public float MinAngle { get; set; }
		
		[field: SerializeField]
		public float MaxAngle { get; set; }
	}
}