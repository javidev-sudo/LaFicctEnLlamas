using System.Runtime.InteropServices;

namespace CookieJarTools.TerrainMolder.Runtime.Gpu
{
	[StructLayout(LayoutKind.Sequential)]
	public struct TextureRuleData
	{
		public float MinHeight; // Minimum terrain height for this rule to apply.
		public float MaxHeight; // Maximum terrain height for this rule to apply.
		public float MinAngle; // Minimum slope angle for this rule to apply.
		public float MaxAngle; // Maximum slope angle for this rule to apply.
		public int Channel; // Texture channel index (used to identify the correct splatmap layer).
		public int UseBlendMask;// Using an int as a bool, to control whether to use the blend curve or not.
		public int UseHeightMapMask; // Using an int as a bool, to control whether to use the height mask or not.
		public int BlendCurveIndex; // used for shader to know which curve index to use
	}
}