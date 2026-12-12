using CookieJar.Editor.Utils;
using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CookieJarTools.TerrainMolder.Editor.Ui
{
	internal partial class TerrainMolderWindow
	{
		private List<Terrain> terrains;
		private Terrain firstTerrain;
		private bool terrainsCacheDirty = true;

		private void Update()
		{
			UpdateCurrentStamp();
		}

		private void MarkTerrainsCacheDirty() => terrainsCacheDirty = true;

		private void UpdateCurrentStamp(bool force = false)
		{
			var stamp = TerrainManager.GetCurrentStamp();

			if (stamp != null)
			{
				if (force)
				{
					stamp.IsDirty = true;
					terrainsCacheDirty = true;
				}

				_ = UpdateStamp(stamp, GetCachedStampableTerrains());
			}

			if (!showingIntroUi && TerrainManager.TerrainStampData == null)
			{
				BuildIntroUi();
			}
		}

		private void UpdateTerrainSplatmapTextures()
		{
			var terrainStampData = TerrainManager.TerrainStampData;
			if (terrainStampData == null) return;

			terrainStampData.UpdateTerrainLayers(GetCachedStampableTerrains());
		}

		/// <summary>
		/// Returns the stampable terrains, cached between hierarchy changes so the
		/// scene isn't searched every editor tick.
		/// </summary>
		private List<Terrain> GetCachedStampableTerrains()
		{
			if (terrainsCacheDirty || terrains == null)
			{
				terrains = TerrainManager.FindStampableTerrains();
				firstTerrain = terrains.Count > 0 ? terrains[0] : null;
				terrainsCacheDirty = false;
			}
			return terrains;
		}
		
		private void ForceOnSceneGUI()
		{
			EditorApplication.delayCall += () =>
			{
				var sceneView = SceneView.lastActiveSceneView;
				if (sceneView != null)
				{
					sceneView.Repaint();
				}
			};
		}

		private void OnSceneGUI(SceneView sceneView)
		{
			var stamp = TerrainManager.GetCurrentStamp();
			if (stamp == null || firstTerrain == null) return;
				
			var terrainData = firstTerrain.terrainData;
			if (terrainData == null)
			{
				Debug.LogError($"Terrain {firstTerrain.name} has no terrain data, Terrain Molder will not be able to modify terrain");
				return;
			}

			// Stamp Y is stored relative to the terrain's Y position; gizmos are
			// drawn in world space, and edits write back relative deltas.
			var terrainY = firstTerrain.GetPosition().y;

			// Spline stamps are shaped purely by their control points; the stamp
			// position is derived from them, so only the point handles are shown.
			if (stamp.StampType == StampType.Spline)
			{
				DrawSplineHandles(stamp, terrainY);
				DrawTerrainBorderOutline();
				return;
			}

			var stampPosition = stamp.Position;
			var stampScale = stamp.Scale;
			var stampRotation = stamp.Rotation;
			var gizmoPosition = new Vector3(stampPosition.x, terrainY + stampPosition.y, stampPosition.z);

			var terrainHeight = terrainData.size.y;

			var handleSize = HandleUtility.GetHandleSize(gizmoPosition);
			var stampQuaternionRotation = Quaternion.Euler(0, stampRotation.y, 0);

			//Position Handle
			var newPosition = Handles.PositionHandle(gizmoPosition, stampQuaternionRotation);

			//Rotation Handle: mesh stamps rotate on all three axes, others on Y only.
			var newRotationY = stampRotation.y;
			if (stamp.StampType == StampType.Height3D)
			{
				EditorGUI.BeginChangeCheck();
				var newRotation = Handles.RotationHandle(Quaternion.Euler(stampRotation), gizmoPosition);
				if (EditorGUI.EndChangeCheck())
				{
					stamp.Rotation = newRotation.eulerAngles;
					stamp.IsDirty = true;
				}
			}
			else
			{
				newRotationY = Handles
					.Disc(stampQuaternionRotation, gizmoPosition, Vector3.up, handleSize * 1.5f, false, 0).eulerAngles.y;
			}

			if (stamp.StampDatas == null || stamp.StampDatas.Count == 0)
			{
				stamp.CalculateStampPropertiesForTerrains(terrains);
			}
			var bounds = UiHelpers.GetWorldBounds(firstTerrain, stamp);
			var boundsExtents = bounds.extents;

			//X and Z Scale Handles
			var newXZScale = CreateXZScaleHandles(gizmoPosition, boundsExtents, stampRotation.y, stampScale,
				stampQuaternionRotation, handleSize);

			//Y Scale Handles
			var newYScale = CreateYScaleHandles(gizmoPosition, boundsExtents, stampScale, stampRotation.y,
				stampQuaternionRotation, handleSize, terrainHeight);

			//Update Results
			if (newPosition != gizmoPosition)
			{
				stamp.Position += newPosition - gizmoPosition;
				stamp.IsDirty = true;
			}
			
			if (newRotationY != stampRotation.y)
			{
				var rotation = stamp.Rotation;
				rotation.y = newRotationY;
				stamp.Rotation = rotation;
				stamp.IsDirty = true;
			}
			
			if (newXZScale != stampScale.x)
			{
				var difference = newXZScale - stampScale.x;
				stampScale.x = stampScale.z += difference / 10;
				stamp.Scale = stampScale;
				stamp.IsDirty = true;
			}
			
			if (newYScale != stampScale.y)
			{
				stampScale.y = newYScale;
				stamp.Scale = stampScale;
				stamp.IsDirty = true;
			}

			DrawTerrainBorderOutline();
		}

		/// <summary>
		/// Draws position handles for each spline control point and the resulting
		/// curve, so roads can be shaped directly in the scene view. The stamp's
		/// position is recomputed from the points, so no stamp gizmos are needed.
		/// </summary>
		private static void DrawSplineHandles(TerrainStamp stamp, float terrainY)
		{
			var points = stamp.SplinePoints;
			if (points == null || points.Count == 0) return;

			// Stamp Y is relative to the terrain's Y position; handles draw in world space.
			var worldPosition = new Vector3(stamp.Position.x, terrainY + stamp.Position.y, stamp.Position.z);
			var transform = Matrix4x4.TRS(worldPosition, Quaternion.Euler(stamp.Rotation), stamp.Scale);
			var inverse = transform.inverse;

			// Keep the scales list in step with the points (missing entries = 1).
			var scales = stamp.SplinePointScales ??= new System.Collections.Generic.List<float>();
			while (scales.Count < points.Count)
			{
				scales.Add(1f);
			}

			var anyPointMoved = false;
			for (var i = 0; i < points.Count; i++)
			{
				var world = transform.MultiplyPoint3x4(points[i]);
				EditorGUI.BeginChangeCheck();
				var newWorld = Handles.PositionHandle(world, Quaternion.identity);
				if (EditorGUI.EndChangeCheck())
				{
					points[i] = inverse.MultiplyPoint3x4(newWorld);
					anyPointMoved = true;
				}

				// Per-point scale handle floating above the point.
				var handleSize = HandleUtility.GetHandleSize(world);
				var scaleHandlePosition = world + Vector3.up * handleSize * 1.4f;
				EditorGUI.BeginChangeCheck();
				var newScale = Handles.ScaleValueHandle(scales[i], scaleHandlePosition, Quaternion.identity,
					handleSize * 0.6f, Handles.CubeHandleCap, 0f);
				if (EditorGUI.EndChangeCheck())
				{
					scales[i] = Mathf.Max(newScale, 0f);
					stamp.IsDirty = true;
				}
			}

			if (anyPointMoved)
			{
				RecenterSplineStamp(stamp);
				stamp.IsDirty = true;
			}

			var sampled = TerrainStamp.SampleSpline(points, transform, 16, stamp.SplineClosed);
			if (sampled.Count >= 2)
			{
				Handles.color = new Color(0.18f, 0.53f, 0.94f);
				Handles.DrawAAPolyLine(3f, sampled.ToArray());
				Handles.color = Color.white;

				HandleSplinePointInsertion(stamp, sampled, inverse, 16);
			}
		}

		private const float SPLINE_PICK_DISTANCE = 12f;
		private static readonly int splineCurveControlHint = "TerrainMolderSplineCurve".GetHashCode();

		/// <summary>
		/// Double-clicking on the spline curve inserts a new control point there,
		/// with its per-point scale interpolated from the neighbours. The curve is
		/// registered as a scene view control so clicks landing on it are claimed
		/// by the tool instead of falling through and selecting scene objects.
		/// </summary>
		private static void HandleSplinePointInsertion(TerrainStamp stamp, List<Vector3> sampled, Matrix4x4 inverse, int subdivisionsPerSegment)
		{
			var controlId = GUIUtility.GetControlID(splineCurveControlHint, FocusType.Passive);
			var evt = Event.current;

			switch (evt.GetTypeForControl(controlId))
			{
				case EventType.Layout:
					HandleUtility.AddControl(controlId, DistanceToSpline(sampled, evt.mousePosition, out _, out _));
					break;

				case EventType.MouseDown:
					if (evt.button != 0 || HandleUtility.nearestControl != controlId) break;
					if (DistanceToSpline(sampled, evt.mousePosition, out var bestIndex, out var bestT) > SPLINE_PICK_DISTANCE) break;

					// Claim the click (and the mouse up below) so the scene view
					// never treats it as an object selection.
					GUIUtility.hotControl = controlId;
					if (evt.clickCount == 2 && bestIndex >= 0)
					{
						InsertSplinePoint(stamp, sampled, inverse, subdivisionsPerSegment, bestIndex, bestT);
					}
					evt.Use();
					break;

				case EventType.MouseUp:
					if (GUIUtility.hotControl != controlId) break;
					GUIUtility.hotControl = 0;
					evt.Use();
					break;
			}
		}

		/// <summary>
		/// Returns the screen-space distance from the mouse to the sampled polyline,
		/// along with the closest segment index and the position along that segment.
		/// </summary>
		private static float DistanceToSpline(List<Vector3> sampled, Vector2 mousePosition, out int bestIndex, out float bestT)
		{
			var bestDistance = float.MaxValue;
			bestIndex = -1;
			bestT = 0f;

			for (var i = 0; i + 1 < sampled.Count; i++)
			{
				var a = HandleUtility.WorldToGUIPoint(sampled[i]);
				var b = HandleUtility.WorldToGUIPoint(sampled[i + 1]);
				var distance = HandleUtility.DistancePointToLineSegment(mousePosition, a, b);
				if (distance < bestDistance)
				{
					bestDistance = distance;
					bestIndex = i;
					var ab = b - a;
					var lengthSq = Vector2.Dot(ab, ab);
					bestT = lengthSq > 1e-5f ? Mathf.Clamp01(Vector2.Dot(mousePosition - a, ab) / lengthSq) : 0f;
				}
			}

			return bestDistance;
		}

		private static void InsertSplinePoint(TerrainStamp stamp, List<Vector3> sampled, Matrix4x4 inverse, int subdivisionsPerSegment, int bestIndex, float bestT)
		{
			var points = stamp.SplinePoints;
			var segmentCount = stamp.SplineClosed ? points.Count : points.Count - 1;
			var controlSegment = Mathf.Clamp(bestIndex / subdivisionsPerSegment, 0, segmentCount - 1);
			var insertIndex = controlSegment + 1;

			var worldPoint = Vector3.Lerp(sampled[bestIndex], sampled[bestIndex + 1], bestT);
			points.Insert(insertIndex, inverse.MultiplyPoint3x4(worldPoint));

			// Matching scale entry, blended from the neighbouring points (the list
			// was padded to the point count before the handles were drawn).
			var scales = stamp.SplinePointScales;
			if (scales != null && scales.Count > 0)
			{
				var previousScale = scales[Mathf.Min(controlSegment, scales.Count - 1)];
				var nextScale = scales[(controlSegment + 1) % scales.Count];
				scales.Insert(Mathf.Min(insertIndex, scales.Count), (previousScale + nextScale) * 0.5f);
			}

			stamp.IsDirty = true;
			if (TerrainManager.TerrainStampData != null)
			{
				EditorUtility.SetDirty(TerrainManager.TerrainStampData);
			}
		}

		/// <summary>
		/// Moves the stamp position to the centroid of the spline points and
		/// re-expresses the points relative to it, leaving the world-space path
		/// unchanged. Keeps the auto-computed position meaningful as points move.
		/// </summary>
		private static void RecenterSplineStamp(TerrainStamp stamp)
		{
			var points = stamp.SplinePoints;
			if (points == null || points.Count == 0) return;

			var transform = Matrix4x4.TRS(stamp.Position, Quaternion.Euler(stamp.Rotation), stamp.Scale);

			var center = Vector3.zero;
			foreach (var point in points)
			{
				center += transform.MultiplyPoint3x4(point);
			}
			center /= points.Count;
			// The stamp's Y position stays a pure height offset; the points carry
			// the height profile.
			center.y = stamp.Position.y;

			if ((center - stamp.Position).sqrMagnitude < 1e-8f) return;

			var newInverse = Matrix4x4.TRS(center, Quaternion.Euler(stamp.Rotation), stamp.Scale).inverse;
			for (var i = 0; i < points.Count; i++)
			{
				points[i] = newInverse.MultiplyPoint3x4(transform.MultiplyPoint3x4(points[i]));
			}

			stamp.Position = center;
		}

		private static float CreateYScaleHandles(Vector3 stampPosition, Vector3 boundsExtents, Vector3 stampScale,
			float stampRotation, Quaternion stampQuaternionRotation, float handleSize, float terrainHeight)
		{
			var pos1 = new Vector3(stampPosition.x + boundsExtents.x,
				stampPosition.y,
				stampPosition.z - boundsExtents.z);
			var pos2 = new Vector3(stampPosition.x - boundsExtents.x,
				stampPosition.y,
				stampPosition.z - boundsExtents.z);
			var pos3 = new Vector3(stampPosition.x - boundsExtents.x,
				stampPosition.y,
				stampPosition.z + boundsExtents.z);
			var pos4 = new Vector3(stampPosition.x + boundsExtents.x,
				stampPosition.y,
				stampPosition.z + boundsExtents.z);
				
			var yIncrease = new Vector3(0, (stampScale.y * 2) * terrainHeight, 0);
			Handles.DrawDottedLine(
				RotationUtilities.RotatePointAroundPivot(pos1, stampPosition, stampRotation),
				RotationUtilities.RotatePointAroundPivot(pos1 + yIncrease, stampPosition, stampRotation),
				2
			);
				
			Handles.DrawDottedLine(
				RotationUtilities.RotatePointAroundPivot(pos2, stampPosition, stampRotation),
				RotationUtilities.RotatePointAroundPivot(pos2 + yIncrease, stampPosition, stampRotation),
				2
			);
				
			Handles.DrawDottedLine(
				RotationUtilities.RotatePointAroundPivot(pos3, stampPosition, stampRotation),
				RotationUtilities.RotatePointAroundPivot(pos3 + yIncrease, stampPosition, stampRotation),
				2
			);
				
			Handles.DrawDottedLine(
				RotationUtilities.RotatePointAroundPivot(pos4, stampPosition, stampRotation),
				RotationUtilities.RotatePointAroundPivot(pos4 + yIncrease, stampPosition, stampRotation),
				2
			);
				
			var newYScale = stampScale.y;
			newYScale = Handles.ScaleValueHandle(newYScale,
				RotationUtilities.RotatePointAroundPivot(pos1 + yIncrease, stampPosition, stampRotation),
				stampQuaternionRotation,
				handleSize / 1.5f,
				Handles.CubeHandleCap,
				0f);
				
			newYScale = Handles.ScaleValueHandle(newYScale,
				RotationUtilities.RotatePointAroundPivot(pos2 + yIncrease, stampPosition, stampRotation),
				stampQuaternionRotation,
				handleSize / 1.5f,
				Handles.CubeHandleCap,
				0f);
				
			newYScale = Handles.ScaleValueHandle(newYScale,
				RotationUtilities.RotatePointAroundPivot(pos3 + yIncrease, stampPosition, stampRotation),
				stampQuaternionRotation,
				handleSize / 1.5f,
				Handles.CubeHandleCap,
				0f);
				
			newYScale = Handles.ScaleValueHandle(newYScale,
				RotationUtilities.RotatePointAroundPivot(pos4 + yIncrease, stampPosition, stampRotation),
				stampQuaternionRotation,
				handleSize / 1.5f,
				Handles.CubeHandleCap,
				0f);
			return newYScale;
		}

		private static float CreateXZScaleHandles(Vector3 stampPosition, Vector3 boundsExtents, float stampRotation,
			Vector3 stampScale, Quaternion stampQuaternionRotation, float handleSize)
		{
			var verts = new Vector3[]
			{
				RotationUtilities.RotatePointAroundPivot(
					new Vector3(stampPosition.x - boundsExtents.x,
						stampPosition.y,
						stampPosition.z - boundsExtents.z),
					stampPosition,
					stampRotation),
				RotationUtilities.RotatePointAroundPivot(
					new Vector3(stampPosition.x - boundsExtents.x,
						stampPosition.y,
						stampPosition.z + boundsExtents.z),
					stampPosition,
					stampRotation),
				RotationUtilities.RotatePointAroundPivot(
					new Vector3(stampPosition.x + boundsExtents.x,
						stampPosition.y,
						stampPosition.z + boundsExtents.z),
					stampPosition,
					stampRotation),
				RotationUtilities.RotatePointAroundPivot(
					new Vector3(stampPosition.x + boundsExtents.x,
						stampPosition.y,
						stampPosition.z - boundsExtents.z),
					stampPosition,
					stampRotation),
			};
			
			Handles.DrawSolidRectangleWithOutline(verts, new Color(0.5f, 0.5f, 0.5f, 0.1f), new Color(0, 0, 0, 1));

			var newXZScale = stampScale.x;
			foreach (var posCube in verts)
			{
				newXZScale = Handles.ScaleValueHandle(newXZScale,
					posCube,
					stampQuaternionRotation,
					handleSize / 1.5f,
					Handles.CubeHandleCap,
					0f);
			}

			return newXZScale;
		}

		private void DrawTerrainBorderOutline()
		{
			if (terrains == null || terrains.Count == 0) return;
			
			var minX = float.MaxValue;
			var minZ = float.MaxValue;
			var maxX = float.MinValue;
			var maxZ = float.MinValue;

			foreach (var terrain in terrains)
			{
				// The cached list can go stale between updates (terrain deleted,
				// terrain data removed), so skip anything no longer valid.
				if (terrain == null || terrain.terrainData == null) continue;

				var position = terrain.GetPosition();
				var bounds = terrain.terrainData.bounds;
				bounds.min += position;
				bounds.max += position;

				if (bounds.min.x < minX) minX = bounds.min.x;
				if (bounds.min.z < minZ) minZ = bounds.min.z;
				if (bounds.max.x > maxX) maxX = bounds.max.x;
				if (bounds.max.z > maxZ) maxZ = bounds.max.z;
			}

			if (minX == float.MaxValue) return;

			var verts = new Vector3[]
			{
				new Vector3(minX, 0, minZ),
				new Vector3(maxX, 0, minZ),
				new Vector3(maxX, 0, maxZ),
				new Vector3(minX, 0, maxZ),
			};
			
			Handles.DrawSolidRectangleWithOutline(verts, new Color(0.63f, 1f, 0.52f, 0f), new Color(0.18f, 0.53f, 0.94f));
		}
	}
}