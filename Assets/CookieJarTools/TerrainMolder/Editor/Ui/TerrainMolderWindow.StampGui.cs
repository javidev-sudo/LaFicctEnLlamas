using CookieJar.Editor.Utils;
using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace CookieJarTools.TerrainMolder.Editor.Ui
{
	internal partial class TerrainMolderWindow
	{
		private void CreateStampEditor(SerializedProperty terrainStampProperty)
		{
			ClearStampEditor();

			var nameProp        = terrainStampProperty.FindPropertyRelative("<Name>k__BackingField");
			var textureProp     = terrainStampProperty.FindPropertyRelative("<StampTexture>k__BackingField");
			var meshProp        = terrainStampProperty.FindPropertyRelative("<StampMesh>k__BackingField");
			var stampTypeProp   = terrainStampProperty.FindPropertyRelative("<StampType>k__BackingField");
			var positionProp    = terrainStampProperty.FindPropertyRelative("<Position>k__BackingField");
			var rotationProp    = terrainStampProperty.FindPropertyRelative("<Rotation>k__BackingField");
			var scaleProp       = terrainStampProperty.FindPropertyRelative("<Scale>k__BackingField");
			var additiveProp    = terrainStampProperty.FindPropertyRelative("<Additive>k__BackingField");
			var maskProp        = terrainStampProperty.FindPropertyRelative("<Mask>k__BackingField");
			var maskCurveProp   = terrainStampProperty.FindPropertyRelative("<MaskCurve>k__BackingField");
			var textureRulesProp= terrainStampProperty.FindPropertyRelative("<TextureRules>k__BackingField");
			var splinePointsProp= terrainStampProperty.FindPropertyRelative("<SplinePoints>k__BackingField");
			var splineWidthProp = terrainStampProperty.FindPropertyRelative("<SplineWidth>k__BackingField");
			var splineFalloffProp = terrainStampProperty.FindPropertyRelative("<SplineFalloff>k__BackingField");
			var splineModeProp  = terrainStampProperty.FindPropertyRelative("<SplineHeightMode>k__BackingField");
			var splatShapeProp  = terrainStampProperty.FindPropertyRelative("<SplatShape>k__BackingField");
			var strengthProp    = terrainStampProperty.FindPropertyRelative("<Strength>k__BackingField");
			var noiseStrengthProp = terrainStampProperty.FindPropertyRelative("<NoiseStrength>k__BackingField");
			var noiseScaleProp  = terrainStampProperty.FindPropertyRelative("<NoiseScale>k__BackingField");

			var stampType = (StampType)stampTypeProp.intValue;

			// Warns when the stamp's configured heights can exceed the terrain's
			// height range and would clip flat at the ceiling. Polled so it reacts
			// to gizmo edits as well as field edits.
			var ceilingWarning = new Label();
			ceilingWarning.AddToClassList("stamp__ceiling__warning");
			ceilingWarning.style.display = DisplayStyle.None;
			stampEditorContainer.Add(ceilingWarning);
			ceilingWarning.schedule.Execute(() => UpdateCeilingWarning(ceilingWarning)).Every(500);

			stampEditorContainer.Add(UiHelpers.CreateHeader("General"));
			stampEditorContainer.Add(nameProp.CreatePropertyField());

			// Splat-only and spline stamps have no height source; splat-only never
			// modifies heights and splines always blend, so additive doesn't apply.
			if (stampType != StampType.SplatmapOnly && stampType != StampType.Spline)
			{
				// Show the field matching the stamp's source; both refresh the list thumbnail.
				var sourceProp = stampType == StampType.Height3D ? meshProp : textureProp;
				var sourceField = sourceProp.CreatePropertyField();
				RegisterStampFieldCallback(sourceField, () =>
				{
					OnCurrentHeightmapValueChanged?.Invoke();
					MarkCurrentStampDirty();
				});
				stampEditorContainer.Add(sourceField);

				if (stampType == StampType.Height3D)
				{
					var meshInfo = new Label(
						"3D stamps raycast straight down onto the mesh: only its top surface, as seen " +
						"from above, becomes the heightmap. Undersides, overhangs and interior detail " +
						"are ignored. Scale Y sets the result's height as a fraction of the terrain's " +
						"height range.");
					meshInfo.AddToClassList("biome__info__label");
					stampEditorContainer.Add(meshInfo);
				}

				AddTrackedField(additiveProp);
			}
			stampEditorContainer.Add(UiHelpers.CreateSeparator());

			stampEditorContainer.Add(UiHelpers.CreateHeader("Transform"));
			// Spline stamps derive their position from the control points.
			if (stampType != StampType.Spline)
			{
				var positionField = positionProp.CreatePropertyField();
				positionField.tooltip = "X and Z are world positions. Y is relative to the terrain's " +
										"Y position (world height = Terrain Y + this Y), so moving the " +
										"terrain vertically carries its stamps with it.";
				RegisterStampFieldCallback(positionField, MarkCurrentStampDirty);
				stampEditorContainer.Add(positionField);
			}
			AddTrackedField(rotationProp);
			AddTrackedField(scaleProp);
			stampEditorContainer.Add(UiHelpers.CreateSeparator());

			if (stampType == StampType.Spline)
			{
				stampEditorContainer.Add(UiHelpers.CreateHeader("Spline"));
				AddTrackedField(splineModeProp);
				AddTrackedField(terrainStampProperty.FindPropertyRelative("<SplineClosed>k__BackingField"));
				AddTrackedField(splineWidthProp);
				AddTrackedField(splineFalloffProp);
				AddTrackedField(splinePointsProp);
				AddTrackedField(terrainStampProperty.FindPropertyRelative("<SplinePointScales>k__BackingField"));
				stampEditorContainer.Add(UiHelpers.CreateSeparator());

				// Optional height texture repeated along the path (mountain ridges,
				// canyon profiles). Swapping it also refreshes the list thumbnail.
				stampEditorContainer.Add(UiHelpers.CreateHeader("Height Texture"));
				var splineTextureField = new PropertyField(textureProp, "Height Texture")
				{
					name = textureProp.name,
					tooltip = "Optional heightmap sampled along the spline: it repeats every " +
							  "Repeat Distance metres and spans the spline's width. Scale Y " +
							  "controls its height. Leave empty for a flat road profile."
				};
				splineTextureField.BindProperty(textureProp);
				RegisterStampFieldCallback(splineTextureField, () =>
				{
					OnCurrentHeightmapValueChanged?.Invoke();
					MarkCurrentStampDirty();
				});
				stampEditorContainer.Add(splineTextureField);
				AddTrackedField(terrainStampProperty.FindPropertyRelative("<SplineRepeatDistance>k__BackingField"));
				AddTrackedField(terrainStampProperty.FindPropertyRelative("<SplineBlendDistance>k__BackingField"));
				AddTrackedField(terrainStampProperty.FindPropertyRelative("<SplineEndFade>k__BackingField"));
				AddTrackedField(terrainStampProperty.FindPropertyRelative("<SplineTextureRotation>k__BackingField"));
				AddTrackedField(terrainStampProperty.FindPropertyRelative("<SplineRandomRotation>k__BackingField"));
				AddTrackedField(terrainStampProperty.FindPropertyRelative("<SplineRandomOffset>k__BackingField"));
				AddTrackedField(terrainStampProperty.FindPropertyRelative("<SplineEdgeSoftness>k__BackingField"));
				stampEditorContainer.Add(UiHelpers.CreateSeparator());
			}

			var isFalloffOnly = stampType == StampType.SplatmapOnly || stampType == StampType.Spline;
			stampEditorContainer.Add(UiHelpers.CreateHeader(isFalloffOnly ? "Falloff" : "Masks"));
			if (stampType == StampType.SplatmapOnly)
			{
				AddTrackedField(splatShapeProp);
				AddTrackedField(strengthProp);
			}
			if (stampType != StampType.Spline)
			{
				AddTrackedField(maskProp);
			}
			AddTrackedField(maskCurveProp);

			if (isFalloffOnly)
			{
				stampEditorContainer.Add(UiHelpers.CreateSeparator());
				stampEditorContainer.Add(UiHelpers.CreateHeader("Noise"));
				AddTrackedField(noiseStrengthProp);
				AddTrackedField(noiseScaleProp);
			}

			// Texture rules get their own card below the fields. A stamp can use a
			// shared biome's rules instead of carrying its own.
			textureRulesContainer.style.display = DisplayStyle.Flex;
			textureRulesContainer.Add(UiHelpers.CreateHeader("Texture Rules"));

			var biomeIdProp = terrainStampProperty.FindPropertyRelative("<BiomeId>k__BackingField");
			var biomes = TerrainManager.TerrainStampData != null ? TerrainManager.TerrainStampData.Biomes : null;
			var rulesArea = new VisualElement();
			rulesArea.AddToClassList("stamp__rules__area");

			if (biomes != null && biomes.Count > 0)
			{
				var choices = new List<string> { "Custom" };
				foreach (var biome in biomes)
				{
					choices.Add(string.IsNullOrEmpty(biome.Name) ? "(unnamed biome)" : biome.Name);
				}

				var currentIndex = 0;
				for (var i = 0; i < biomes.Count; i++)
				{
					if (!string.IsNullOrEmpty(biomes[i].Id) && biomes[i].Id == biomeIdProp.stringValue)
					{
						currentIndex = i + 1;
						break;
					}
				}

				var biomeDropdown = new DropdownField("Biome", choices, currentIndex);
				biomeDropdown.RegisterValueChangedCallback(_ =>
				{
					var index = biomeDropdown.index;
					biomeIdProp.stringValue = index <= 0 ? string.Empty : biomes[index - 1].Id;
					biomeIdProp.serializedObject.ApplyModifiedProperties();
					RebuildRulesArea(index <= 0);
					MarkCurrentStampDirty();
				});
				textureRulesContainer.Add(biomeDropdown);

				RebuildRulesArea(currentIndex <= 0);
			}
			else
			{
				RebuildRulesArea(true);
			}

			textureRulesContainer.Add(rulesArea);
			UiHelpers.Gather(stampEditorContainer);
			UiHelpers.Gather(textureRulesContainer);

			return;

			void RebuildRulesArea(bool useCustomRules)
			{
				rulesArea.Clear();
				if (useCustomRules)
				{
					var rulesField = textureRulesProp.CreatePropertyField();
					rulesField.AddToClassList("stamp__rules__texture-field");
					RegisterStampFieldCallback(rulesField, MarkCurrentStampDirty);
					rulesArea.Add(rulesField);
				}
				else
				{
					var info = new Label("This stamp uses the selected biome's texture rules. Edit them in the Biomes tab.");
					info.AddToClassList("biome__info__label");
					rulesArea.Add(info);
				}
			}

			void AddTrackedField(SerializedProperty property)
			{
				var field = property.CreatePropertyField();
				RegisterStampFieldCallback(field, MarkCurrentStampDirty);
				stampEditorContainer.Add(field);
			}
		}

		/// <summary>
		/// Shows the warning label when the selected stamp's configured heights can
		/// exceed the terrain's height range (they would clip at the ceiling).
		/// </summary>
		private void UpdateCeilingWarning(Label warningLabel)
		{
			var stamp = TerrainManager.GetCurrentStamp();
			if (stamp == null || firstTerrain == null || firstTerrain.terrainData == null
				|| stamp.StampType == StampType.SplatmapOnly || stamp.StampType == StampType.TerrainAssets)
			{
				warningLabel.style.display = DisplayStyle.None;
				return;
			}

			var terrainHeight = firstTerrain.terrainData.size.y;
			float estimatedMax;

			if (stamp.StampType == StampType.Spline)
			{
				var maxPointY = 0f;
				if (stamp.SplinePoints != null)
				{
					foreach (var point in stamp.SplinePoints)
					{
						maxPointY = Mathf.Max(maxPointY, point.y);
					}
				}

				var maxPointScale = 1f;
				if (stamp.SplinePointScales != null)
				{
					foreach (var pointScale in stamp.SplinePointScales)
					{
						maxPointScale = Mathf.Max(maxPointScale, pointScale);
					}
				}

				var textureAmplitude = stamp.StampTexture != null
					? stamp.Scale.y * terrainHeight * maxPointScale
					: 0f;
				estimatedMax = stamp.Position.y + maxPointY * stamp.Scale.y + textureAmplitude;
			}
			else
			{
				// 2D and mesh stamps: normalised shape (0-1) times Scale Y, plus the offset.
				estimatedMax = stamp.Position.y + stamp.Scale.y * terrainHeight;
			}

			var clips = estimatedMax > terrainHeight + 0.5f;
			warningLabel.style.display = clips ? DisplayStyle.Flex : DisplayStyle.None;
			if (clips)
			{
				warningLabel.text = $"This stamp can reach ~{estimatedMax:0} m but the terrain's height range is " +
									$"{terrainHeight:0} m — heights will flatten near the ceiling. Lower Scale Y or " +
									"Position Y, or increase the terrain's height.";
			}
		}

		/// <summary>
		/// Registers a change callback that skips the initial event fired when the
		/// field first binds, so only genuine edits trigger updates.
		/// </summary>
		private static void RegisterStampFieldCallback(PropertyField field, Action onChanged)
		{
			var bound = false;
			field.RegisterValueChangeCallback(_ =>
			{
				if (!bound)
				{
					bound = true;
					return;
				}
				onChanged();
			});
		}

		/// <summary>
		/// Marks the selected stamp dirty so the editor update loop rebuilds the
		/// terrain (throttled while a control is being dragged). Field edits only
		/// apply live when Live Field Updates is enabled; otherwise the Update
		/// Stamp button applies them.
		/// </summary>
		private static void MarkCurrentStampDirty()
		{
			if (!TerrainManager.LiveModeFieldActive()) return;

			var stamp = TerrainManager.GetCurrentStamp();
			if (stamp == null) return;
			stamp.IsDirty = true;
		}
	}
}
