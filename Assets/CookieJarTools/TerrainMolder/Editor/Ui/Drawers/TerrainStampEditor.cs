using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace CookieJarTools.TerrainMolder.Editor.Ui.Drawers
{
	[CustomPropertyDrawer(typeof(TerrainStamp))]
	internal class TerrainStampEditor : PropertyDrawer
	{
		private static string GetStampTypeClass(StampType stampType) => stampType switch
		{
			StampType.Height3D => "stamp__editor__type--3d",
			StampType.SplatmapOnly => "stamp__editor__type--splat",
			StampType.TerrainAssets => "stamp__editor__type--assets",
			StampType.Spline => "stamp__editor__type--spline",
			_ => "stamp__editor__type--2d"
		};

		public override VisualElement CreatePropertyGUI(SerializedProperty property)
		{
			var propertyCopy = property.Copy();
			var container = new VisualElement();
			container.AddToClassList("stamp__editor__drawer");
			
			var stampTextureProperty = propertyCopy.FindPropertyRelative("<StampTexture>k__BackingField");
			var stampTextureValue = stampTextureProperty.objectReferenceValue as Texture2D;
			
			var stampMeshProperty = propertyCopy.FindPropertyRelative("<StampMesh>k__BackingField");
			var stampMeshValue = stampMeshProperty.objectReferenceValue as Mesh;
			
			var stampImage = new Image
			{
				image = stampTextureValue == null ?  AssetPreview.GetAssetPreview(stampMeshValue) : stampTextureValue
			};
			stampImage.AddToClassList("stamp__editor__image");
			if (stampTextureValue == null && stampMeshValue == null)
			{
				// No preview for source-less stamps (e.g. splatmap only); show a tinted block.
				stampImage.AddToClassList("stamp__editor__image--no-preview");
			}
			container.Add(stampImage);
			
			var subContainer = new VisualElement();
			container.Add(subContainer);
			
			var nameProperty = propertyCopy.FindPropertyRelative("<Name>k__BackingField");
			var nameValue = nameProperty.stringValue;

			if (string.IsNullOrEmpty(nameValue))
			{
				if (stampTextureValue != null)
				{
					nameValue = stampTextureValue.name;
				}
				else if (stampMeshValue != null)
				{
					nameValue = stampMeshValue.name;
				}
				else
				{
					nameValue = "No name provided";
				}

				nameProperty.stringValue = nameValue;
				propertyCopy.serializedObject.ApplyModifiedProperties();
			}
			
			var nameLabel = new Label { text = nameValue };
			nameLabel.BindProperty(nameProperty);
			nameLabel.Bind(propertyCopy.serializedObject);
			nameLabel.AddToClassList("stamp__editor__label");
			subContainer.Add(nameLabel);
			
			var stampTypeProperty = propertyCopy.FindPropertyRelative("<StampType>k__BackingField");
			var stampTypeValue = stampTypeProperty.enumValueIndex;
			var stampTypeName = stampTypeProperty.enumDisplayNames[stampTypeValue];
			var stampTypeLabel = new Label { text = stampTypeName };
			stampTypeLabel.AddToClassList("stamp__editor__type");
			stampTypeLabel.AddToClassList(GetStampTypeClass((StampType)stampTypeProperty.intValue));
			subContainer.Add(stampTypeLabel);

			// Enable/disable toggle; disabled stamps are skipped by the pipeline.
			var enabledProperty = propertyCopy.FindPropertyRelative("<Enabled>k__BackingField");
			var enabledToggle = new Toggle
			{
				tooltip = "Enable or disable this stamp. Disabled stamps contribute no heights, textures or details."
			};
			enabledToggle.BindProperty(enabledProperty);
			enabledToggle.AddToClassList("stamp__editor__enabled-toggle");
			container.EnableInClassList("stamp__editor__drawer--disabled", !enabledProperty.boolValue);

			enabledToggle.RegisterValueChangedCallback(evt =>
			{
				container.EnableInClassList("stamp__editor__drawer--disabled", !evt.newValue);
			});
			// Rebuild only on genuine user clicks. Value-change events also fire
			// whenever rows rebind (list reorders, data loads), and rebuilding
			// there froze the editor with a burst of full passes.
			//
			// The rebuild waits a tick. The toggle writes the new value through the
			// binding rather than onto the stamp, so rebuilding inside the click reads
			// the value the stamp had before it, and the terrain comes out a click
			// behind: switched off in the list and still on the ground.
			enabledToggle.RegisterCallback<ClickEvent>(evt =>
			{
				EditorApplication.delayCall += () => _ = TerrainManager.UpdateAllStamps(true);
			});
			container.Add(enabledToggle);

			TerrainMolderWindow.OnCurrentHeightmapValueChanged += UpdateStampTexture;
			TerrainMolderWindow.OnStampSelectionChanged += HandleStampSelectionChanged;
				
			return container;
			
			void HandleStampSelectionChanged()
			{
				Unsubscribe();
				TerrainMolderWindow.OnCurrentHeightmapValueChanged += UpdateStampTexture;
			}

			void UpdateStampTexture()
			{
				if (propertyCopy == null)
				{
					Unsubscribe();
					return;
				}
				try
				{
					var stampTextureProperty = propertyCopy.FindPropertyRelative("<StampTexture>k__BackingField");
					var texture = stampTextureProperty.objectReferenceValue as Texture2D;
					
					var stampMeshProperty = propertyCopy.FindPropertyRelative("<StampMesh>k__BackingField");
					var stampMeshValue = stampMeshProperty.objectReferenceValue as Mesh;
					
					if (texture != null)
					{
						stampImage.image = texture;
					}
					else if (stampMeshValue != null)
					{
						stampImage.image = AssetPreview.GetAssetPreview(stampMeshValue);
					}
					else
					{
						Unsubscribe();
					}
				}
#pragma warning disable CS0168 // Variable is declared but never used
				catch (Exception _)
#pragma warning restore CS0168 // Variable is declared but never used
				{
					Unsubscribe();
				}
			}

			void Unsubscribe()
			{
				TerrainMolderWindow.OnCurrentHeightmapValueChanged -= UpdateStampTexture;
				TerrainMolderWindow.OnStampSelectionChanged -= HandleStampSelectionChanged;
			}
		}
	}
}