using UnityEngine;

namespace CookieJar.Editor.Utils
{
	internal static class RotationUtilities
	{
		/// <summary>
		/// Rotates a point around a pivot by the given angle along the specified axis.
		/// </summary>
		/// <param name="point">The original point to rotate.</param>
		/// <param name="pivot">The pivot point to rotate around.</param>
		/// <param name="angleDegrees">The rotation angle in degrees.</param>
		/// <param name="axis">The axis to rotate around.</param>
		/// <returns>The rotated position.</returns>
		public static Vector3 RotatePointAroundPivot(Vector3 point, Vector3 pivot, float angleDegrees, Vector3 axis)
		{
			var rotation = Quaternion.AngleAxis(angleDegrees, axis);
			return pivot + rotation * (point - pivot);
		}

		/// <summary>
		/// Rotates a point around a pivot by the given angle about the Y axis.
		/// </summary>
		/// <param name="point">The original point to rotate.</param>
		/// <param name="pivot">The pivot point to rotate around.</param>
		/// <param name="angleDegrees">The rotation angle in degrees.</param>
		/// <returns>The rotated position.</returns>
		public static Vector3 RotatePointAroundPivot(Vector3 point, Vector3 pivot, float angleDegrees)
		{
			return RotatePointAroundPivot(point, pivot, angleDegrees, Vector3.up);
		}
	}
}