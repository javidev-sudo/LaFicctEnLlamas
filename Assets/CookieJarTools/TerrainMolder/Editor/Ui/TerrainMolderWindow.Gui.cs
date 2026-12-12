using CookieJar.Editor.Utils;
using CookieJarTools.TerrainMolder.Runtime.TerrainModification;
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using TerrainLayer = CookieJarTools.TerrainMolder.Runtime.TerrainModification.TerrainLayer;

namespace CookieJarTools.TerrainMolder.Editor.Ui
{
	internal partial class TerrainMolderWindow
	{
		public static event Action OnSplatmapCollectionSizeChanged;
		public static event Action OnCurrentSplatmapTextureChanged;
		public static event Action OnCurrentHeightmapValueChanged;
		public static event Action OnStampSelectionChanged;
		public static event Action OnSplatmapSelectionChanged;
		
		[SerializeField]
		private StyleSheet mainStyleSheet;
		
		private ScrollView stampEditorContainer;
		private VisualElement textureRulesContainer;
		private ScrollView splatmapEditorContainer;
		private ScrollView biomeEditorContainer;
		private Button disableButton;
		private Button liveStampModeButton;
		private Button liveFieldUpdatesButton;
		private ListView stampDataListView;
		private Button splatmapAddButton;
		private Label splatmapCountLabel;
		private int currentSelectedIndex = -1;
		
		private bool showingIntroUi = true;
			
		private const float NarrowWidth = 760f;
		private const float TinyWidth = 560f;

		private void CreateGUI()
		{
			var styleSheets = UiUtils.LoadStyleSheets("CookieJarTerrainMolder");
			if (styleSheets == null) return;

			foreach (var styleSheet in styleSheets)
			{
				rootVisualElement.styleSheets.Add(styleSheet);
			}

			rootVisualElement.RegisterCallback<GeometryChangedEvent>(evt => Room(evt.newRect.width));
		}

		/// <summary>
		/// How much room the window has. Docked down the side of the editor there is no space for a
		/// full-width list beside the stamp being edited, so the list narrows, and narrower still
		/// the two sit one above the other rather than squeezing each other out.
		/// </summary>
		private void Room(float width)
		{
			rootVisualElement.EnableInClassList("tm--narrow", width < NarrowWidth);
			rootVisualElement.EnableInClassList("tm--tiny", width < TinyWidth);
		}

		private void BuildIntroUi()
		{
			rootVisualElement.Clear();
			showingIntroUi = true;
			rootVisualElement.Add(CreateIntroHeader());
			rootVisualElement.Add(CreateIntroBeginUi());
		}
		
		private void BuildUi(SceneTerrainStampData terrainStampData)
		{
			TerrainManager.TerrainStampData = terrainStampData;
			
			rootVisualElement.Clear();
			showingIntroUi = false;
			rootVisualElement.Add(CreateHeader(terrainStampData));

			var tabView = new CustomTabView();
			tabView.AddTab("Stamps", CreateStampPage(terrainStampData), terrainStampData.Stamps.Count);
			tabView.AddTab("Splatmaps", CreateSplatmapDataPage(terrainStampData), terrainStampData.TerrainLayerData.TerrainLayers.Count);
			tabView.AddTab("Biomes", CreateBiomesPage(terrainStampData), terrainStampData.Biomes.Count);
			rootVisualElement.Add(tabView);
			
			TerrainManager.CurrentTerrainLayerCount = 0;
			// Defer the heavy full rebuild so the window paints immediately and the
			// editor stays responsive while loading.
			EditorApplication.delayCall += () => _ = TerrainManager.UpdateAllStamps(true);
		}

		/// <summary>
		/// The first screen. It is the only thing in the window at this point, so it says what the
		/// tool is for, what it is about to do to the scene, and the two ways in.
		/// </summary>
		private VisualElement CreateIntroHeader()
		{
			var container = UiHelpers.Classed(new VisualElement(), "intro");
			container.Add(UiHelpers.CreateBlank("Terrain Icon", "Terrain Molder",
				"Stamp heightmaps, meshes and splines onto the terrains in this scene, and paint their textures by rule. What you build is kept in a scene data asset."));
			return container;
		}

		private VisualElement CreateIntroBeginUi()
		{
			var container = UiHelpers.Classed(new VisualElement(), "intro__begin");
			{
				container.Add(UiHelpers.CreateNote("Enabling this overwrites any terrain already in the open scene.", true));

				var actions = UiHelpers.Classed(new VisualElement(), "intro__actions");
				var createSceneDataAssetButton = new Button(CreateSceneDataAsset)
				{
					text = "Create scene data",
					tooltip = "Make the asset that holds everything you stamp in this scene",
				};
				createSceneDataAssetButton.AddToClassList("create-SceneDataAsset-button");
				actions.Add(createSceneDataAssetButton);

				var loadSceneDataAssetButton = new Button(LoadSceneDataAsset)
				{
					text = "Load one",
					tooltip = "Open a scene data asset you already have",
				};
				loadSceneDataAssetButton.AddToClassList("load-SceneDataAsset-button");
				actions.Add(loadSceneDataAssetButton);
				container.Add(actions);
			}

			return container;

			void CreateSceneDataAsset()
			{
				var filePath = EditorUtility.SaveFilePanel("Save scene data asset", "", "", "asset");
				if (string.IsNullOrEmpty(filePath)) return;
				
				var sceneDataAsset = TerrainManagerEditorHelpers.CreateScriptableObject<SceneTerrainStampData>(filePath);
				
				BuildUi(sceneDataAsset);
			}
		}

		private VisualElement CreateStampPage(SceneTerrainStampData terrainStampData)
		{
			var rootContainer = new VisualElement();
			{
				rootContainer.Add(CreateStampView(terrainStampData));

				var editorColumn = new VisualElement();
				editorColumn.AddToClassList("stamp__editor__column");
				rootContainer.Add(editorColumn);

				stampEditorContainer = new ScrollView
				{
					horizontalScrollerVisibility = ScrollerVisibility.AlwaysVisible
				};
				stampEditorContainer.AddToClassList("stamp__editor__container");
				editorColumn.Add(stampEditorContainer);
				EmptyStampEditor();

				// Texture rules live in their own card below the fields; the rules
				// list scrolls itself, so the card is a plain container.
				textureRulesContainer = new VisualElement();
				textureRulesContainer.AddToClassList("stamp__rules__container");
				textureRulesContainer.style.display = DisplayStyle.None;
				editorColumn.Add(textureRulesContainer);
			}
			rootContainer.AddToClassList("root__container");
			return rootContainer;
		}

		private VisualElement CreateSplatmapDataPage(SceneTerrainStampData terrainStampData)
		{
			var rootContainer = new VisualElement();
			{
				var serializedObject = new SerializedObject(terrainStampData);
				var terrainLayerdataProperty = serializedObject.FindProperty("<TerrainLayerData>k__BackingField");
				var terrainLayersProperty = terrainLayerdataProperty.FindPropertyRelative("<TerrainLayers>k__BackingField");
			
				rootContainer.Add(CreateSplatmapDataList(terrainStampData, terrainLayersProperty));
				
				splatmapEditorContainer = new ScrollView
				{
					horizontalScrollerVisibility = ScrollerVisibility.AlwaysVisible
				};
				splatmapEditorContainer.AddToClassList("stamp__editor__container");
				splatmapEditorContainer.AddToClassList("stamp__editor__container--fill");
				rootContainer.Add(splatmapEditorContainer);
				EmptySplatmapEditor();
			}
			rootContainer.AddToClassList("root__container");
			
			return rootContainer;
		}

		private VisualElement CreateHeader(SceneTerrainStampData terrainStampData)
		{
			var headerContainer = new VisualElement();
			{
				var titleContainer = new VisualElement();
				{
					var headerTitle = new Label("Terrain Molder");
					headerTitle.AddToClassList("header__title");
					titleContainer.Add(headerTitle);

					titleContainer.Add(UiHelpers.CreateFact(terrainStampData.name));
					titleContainer.Add(UiHelpers.CreateFact(TerrainMolderConstData.VERSION));
					titleContainer.Add(UiHelpers.Classed(new VisualElement(), "header__spacer"));

					var loadSceneDataAssetButton = new Button(LoadSceneDataAsset)
					{
						text = "Load",
						tooltip = "Open a different scene data asset"
					};
					loadSceneDataAssetButton.AddToClassList("load-SceneDataAsset-header-button");
					titleContainer.Add(loadSceneDataAssetButton);

					disableButton = new Button(DisableStamping)
					{
						text = "Deselect",
						tooltip = "Deselect the current stamp (or press Escape in the stamp list)."
					};
					disableButton.AddToClassList("header__button--disabled");
					disableButton.AddToClassList("header__button--enabled");
					titleContainer.Add(disableButton);

					var updateButton = new Button(() => UpdateCurrentStamp(true))
					{
						text = "Update stamp",
						tooltip = "Build the terrain again from everything in this asset"
					};
					updateButton.AddToClassList("update__button");
					titleContainer.Add(updateButton);

					//...Future Addition Exporting heightmaps...
					//...Just exploring for now
					// var exportButton = new Button(() =>
					// {
					// 	var terrains = TerrainManager.GetSceneTerrainStampData().Terrains;
					// 	Texture2D texture = ExportTerrainHeightmap.ExportHeightmapTexture(terrains, 4096);
					// 	var savePath = EditorUtility.SaveFilePanel("Save Terrain Stamp Data", Application.dataPath, "TerrainMolder", "exr");
					// 	if (!string.IsNullOrEmpty(savePath))
					// 	{
					// 		if (texture.format != TextureFormat.RGBA32 && texture.format != TextureFormat.ARGB32)
					// 		{
					// 			Texture2D newTexture = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
					// 			newTexture.SetPixels(texture.GetPixels());
					// 			newTexture.Apply();
					// 			texture = newTexture;
					// 		}
					//
					// 		byte[] bytes = texture.EncodeToEXR(Texture2D.EXRFlags.OutputAsFloat);
					// 		File.WriteAllBytes(savePath, bytes);
					// 		AssetDatabase.Refresh();
					// 	}
					// })
					// {
					// 	text = "Export Current Terrain"
					// };
					// titleContainer.Add(exportButton);
				}
				titleContainer.AddToClassList("header__title__container");
				headerContainer.Add(titleContainer);
				
				var headerContent = new VisualElement();
				{
					liveStampModeButton = new Button(ToggleLiveStampMode)
					{
						text = "Live Stamp Mode",
						tooltip = "Update the terrain while dragging the stamp gizmo. " +
								  "Splatmaps update once the drag ends."
					};
					liveStampModeButton.AddToClassList("header__button--button--live");
					if (TerrainManager.LiveModeStampActive())
					{
						liveStampModeButton.AddToClassList("header__button--button--live--enabled");
					}

					liveFieldUpdatesButton = new Button(ToggleLiveFieldUpdates)
					{
						text = "Live Field Updates",
						tooltip = "Apply field edits to the terrain as you make them. " +
								  "When off, use the Update Stamp button to apply changes."
					};
					liveFieldUpdatesButton.AddToClassList("header__button--button--live");
					if (TerrainManager.LiveModeFieldActive())
					{
						liveFieldUpdatesButton.AddToClassList("header__button--button--live--enabled");
					}

					headerContent.Add(UiHelpers.CreateGroup(liveStampModeButton, liveFieldUpdatesButton));

					var liveIntervalSlider = new SliderInt("Every", 0, 250)
					{
						value = terrainStampData.LiveUpdateIntervalMs,
						showInputField = true,
						tooltip = "Minimum time between live terrain rebuilds while dragging. " +
								  "Higher values keep the editor responsive with heavy stamps."
					};
					liveIntervalSlider.RegisterValueChangedCallback(evt =>
					{
						terrainStampData.LiveUpdateIntervalMs = evt.newValue;
						EditorUtility.SetDirty(terrainStampData);
					});
					liveIntervalSlider.AddToClassList("header__live-interval-slider");
					headerContent.Add(UiHelpers.CreateRule());
					headerContent.Add(liveIntervalSlider);
					headerContent.Add(UiHelpers.Classed(new Label("ms"), "header__suffix"));
				}
				headerContent.AddToClassList("header__content");
				headerContainer.Add(headerContent);

				var terrainRow = headerContent;
				{
					var terrainYField = new FloatField("Terrain Y")
					{
						isDelayed = true,
						tooltip = "World Y position of the terrain objects themselves. Moves the " +
								  "whole terrain (and everything stamped on it) without using any " +
								  "of the terrain's height range. Use this when your world sits at " +
								  "e.g. Y = 1500."
					};
					var firstTerrain = TerrainManager.FindStampableTerrains();
					terrainYField.value = terrainStampData.ManageTerrainYPosition
						? terrainStampData.TerrainYPosition
						: firstTerrain.Count > 0 ? firstTerrain[0].GetPosition().y : 0f;
					terrainYField.RegisterValueChangedCallback(evt =>
					{
						terrainStampData.TerrainYPosition = evt.newValue;
						terrainStampData.ManageTerrainYPosition = true;
						EditorUtility.SetDirty(terrainStampData);
						_ = TerrainManager.UpdateAllStamps(true);
					});
					terrainYField.AddToClassList("header__base-height-field");
					terrainRow.Add(terrainYField);

					var baseHeightField = new FloatField("Base Height")
					{
						value = terrainStampData.BaseHeight,
						isDelayed = true,
						tooltip = "Height in metres the terrain surface rests at ABOVE the terrain " +
								  "object, before any stamps are applied. Stamps build on top of this " +
								  "level; it consumes part of the terrain's height range. To move the " +
								  "whole terrain in the world, use Terrain Y instead."
					};
					baseHeightField.RegisterValueChangedCallback(evt =>
					{
						terrainStampData.BaseHeight = Mathf.Max(0f, evt.newValue);
						EditorUtility.SetDirty(terrainStampData);

						// The base layer is captured during initialization, so force a
						// re-initialization and a full rebuild on top of the new base.
						TerrainManager.CurrentHeightmapResolution = 0;
						_ = TerrainManager.UpdateAllStamps(true);
					});
					baseHeightField.AddToClassList("header__base-height-field");
					terrainRow.Add(baseHeightField);
				}
				terrainRow.Insert(terrainRow.childCount - 2, UiHelpers.CreateRule());
			}
			headerContainer.AddToClassList("header__container");
			
			return headerContainer;
		}
		
		private void LoadSceneDataAsset()
		{
			TerrainManagerEditorHelpers.LoadSceneTerrainStampData(OnSelected);

			void OnSelected(SceneTerrainStampData terrainStampData)
			{
				if (terrainStampData == null)
				{
					return;
				}
				
				BuildUi(terrainStampData);
			}
		}

		private void DisableStamping()
		{
			TerrainManager.DisableStamping();
			disableButton.AddToClassList("header__button--enabled");
			stampDataListView.selectedIndex = -1;
			EmptyStampEditor();
			ForceOnSceneGUI();
		}

		private void ToggleLiveStampMode()
		{
			TerrainManager.ToggleLiveStampMode();
			liveStampModeButton.ToggleInClassList("header__button--button--live--enabled");
			var terrainStampData = TerrainManager.TerrainStampData;
			if (terrainStampData != null)
			{
				EditorUtility.SetDirty(terrainStampData);
			}
		}

		private void ToggleLiveFieldUpdates()
		{
			TerrainManager.ToggleLiveFieldMode();
			liveFieldUpdatesButton.ToggleInClassList("header__button--button--live--enabled");
			var terrainStampData = TerrainManager.TerrainStampData;
			if (terrainStampData != null)
			{
				EditorUtility.SetDirty(terrainStampData);
			}
		}
		
		private VisualElement CreateStampView(SceneTerrainStampData terrainStampData)
		{
			var serializedObject = new SerializedObject(terrainStampData);
			var stampsProperty = serializedObject.FindProperty("<Stamps>k__BackingField");
			var stampViewContainer = new VisualElement();
			{
				stampViewContainer.Add(CreateStampDataList(terrainStampData, stampsProperty));
			}
			stampViewContainer.AddToClassList("stamp__view");
			
			stampViewContainer.RegisterCallback<DragUpdatedEvent>(evt =>
			{
				if (DragAndDrop.objectReferences.Any(o => o is not Texture)) return;
					
				DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
				evt.StopPropagation();
				
				stampViewContainer.AddToClassList("object_dragging");
			});
			
			stampViewContainer.RegisterCallback<DragExitedEvent>(evt =>
			{
				EndDrag();
			});
			
			stampViewContainer.RegisterCallback<DragLeaveEvent>(evt =>
			{
				EndDrag();
			});
			
			stampViewContainer.RegisterCallback<DragPerformEvent>(evt =>
			{
				foreach (var objectReference in DragAndDrop.objectReferences)
				{
					if (objectReference is not Texture2D texture2D) continue;
					
					terrainStampData.Stamps.Add(new TerrainStamp(texture2D));
					TerrainManagerEditorHelpers.SaveTerrainStampData();
					UpdateCurrentStamp(true);
					DragAndDrop.AcceptDrag();
					evt.StopPropagation();
				}
			});

			return stampViewContainer;
			
			void EndDrag()
			{
				if (stampViewContainer.ClassListContains("object_dragging"))
				{
					stampViewContainer.RemoveFromClassList("object_dragging");
				}
			}
		}

		private VisualElement CreateStampDataList(SceneTerrainStampData terrainStampData, SerializedProperty stampsProperty)
		{
			var head = UiHelpers.Classed(new VisualElement(), "stamp__list-head");
			head.Add(UiHelpers.Classed(new Label("STAMPS"), "stamp__list-title"));
			var deselectCard = new Button(DisableStamping)
			{
				text = "Deselect",
				tooltip = "Deselect the current stamp (Escape works too)."
			};
			deselectCard.AddToClassList("stamp__deselect__card");
			head.Add(deselectCard);

			var container = new VisualElement
			{
				style = { flexGrow = 1}
			};
			stampDataListView = new ListView
			{
				reorderable = true,
				reorderMode = ListViewReorderMode.Animated,
				showAddRemoveFooter = false,
				showBoundCollectionSize = false,
				selectionType = SelectionType.Single,
				virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight
			};
			stampDataListView.BindProperty(stampsProperty);
			stampDataListView.selectionChanged += _ =>
			{
				currentSelectedIndex = stampDataListView.selectedIndex;
				if (currentSelectedIndex < 0 || currentSelectedIndex >= stampsProperty.arraySize)
				{
					// Clicking empty list space clears the selection; fully deselect
					// so the gizmo and editor let go of the stamp too.
					DisableStamping();
					return;
				}

				OnStampSelectionChanged?.Invoke();
				CreateStampEditor(stampsProperty.GetArrayElementAtIndex(currentSelectedIndex));
				TerrainManager.SetCurrentStampIndex(currentSelectedIndex);

				ForceOnSceneGUI();

				if (disableButton.ClassListContains("header__button--enabled"))
				{
					disableButton.RemoveFromClassList("header__button--enabled");
				}
			};
			stampDataListView.RegisterCallback<KeyDownEvent>(evt =>
			{
				if (evt.keyCode != KeyCode.Escape) return;
				DisableStamping();
				evt.StopPropagation();
			});
			
			stampDataListView.itemIndexChanged += HandleStampOrderChange;
			container.Add(head);
			container.Add(stampDataListView);
			var buttonContainer = new VisualElement();
			buttonContainer.AddToClassList("list_view_add_remove_footer");
			container.Add(buttonContainer);
			var addButton = new Button(OnAdd)
			{
				text = "Add",
				tooltip = "Put a new stamp on the list"
			};
			addButton.AddToClassList("footer__add");
			buttonContainer.Add(addButton);

			buttonContainer.Add(new Button(OnRemove)
			{
				text = "Remove"
			});

			return container;

			void OnAdd()
			{
				var menu = new GenericMenu();
				menu.AddItem(new GUIContent("Texture"), false, AddStampTexture);
				menu.AddItem(new GUIContent("Mesh"), false, AddMeshTexture);
				menu.AddItem(new GUIContent("Splatmap Only"), false, AddSplatmapStamp);
				menu.AddItem(new GUIContent("Spline"), false, AddSplineStamp);
				menu.ShowAsContext();
			}

			void AddSplatmapStamp()
			{
				terrainStampData.Stamps.Add(new TerrainStamp(StampType.SplatmapOnly));
				TerrainManagerEditorHelpers.SaveTerrainStampData();

				UpdateCurrentStamp(true);
			}

			void AddSplineStamp()
			{
				var stamp = new TerrainStamp(StampType.Spline);

				// There is no position gizmo for splines, so start the path at the
				// centre of the first terrain where the handles are easy to find.
				// Y stays 0: stamp Y is relative to the terrain's Y position.
				var stampableTerrains = TerrainManager.FindStampableTerrains();
				if (stampableTerrains.Count > 0)
				{
					var terrain = stampableTerrains[0];
					var terrainSize = terrain.terrainData.size;
					var terrainPosition = terrain.GetPosition();
					stamp.Position = new Vector3(
						terrainPosition.x + terrainSize.x / 2f,
						0f,
						terrainPosition.z + terrainSize.z / 2f);
				}

				terrainStampData.Stamps.Add(stamp);
				TerrainManagerEditorHelpers.SaveTerrainStampData();

				UpdateCurrentStamp(true);
			}

			void AddStampTexture()
			{
				AssetBrowser.ShowAssetBrowser<Texture2D>(OnItemSelected);
				return;

				void OnItemSelected(Texture2D item)
				{
					if (item == null) return;
						
					terrainStampData.Stamps.Add(new TerrainStamp(item));
					TerrainManagerEditorHelpers.SaveTerrainStampData();
						
					UpdateCurrentStamp(true);
				}
			}
			
#pragma warning disable CS8321 // Local function is declared but never used
			void AddMeshTexture()
#pragma warning restore CS8321 // Local function is declared but never used
			{
				AssetBrowser.ShowAssetBrowser<Mesh>(OnItemSelected);
				return;

				void OnItemSelected(Mesh item)
				{
					if (item == null) return;
						
					terrainStampData.Stamps.Add(new TerrainStamp(item));
					TerrainManagerEditorHelpers.SaveTerrainStampData();
						
					UpdateCurrentStamp(true);
				}
			}

			void OnRemove()
			{
				var selectedIndex = stampDataListView.selectedIndex;
				var arraySize = stampsProperty.arraySize - 1;
				var indexToRemove = selectedIndex < 0 || selectedIndex > arraySize ? arraySize : selectedIndex;
				if (indexToRemove >= 0 && indexToRemove < terrainStampData.Stamps.Count)
				{
					terrainStampData.Stamps.RemoveAt(indexToRemove);
					TerrainManagerEditorHelpers.SaveTerrainStampData();
				}

				if (selectedIndex == indexToRemove)
				{
					EmptyStampEditor();
				}

				if (selectedIndex == arraySize)
				{
					TerrainManager.CurrentStampIndex = selectedIndex - 1;
				}

				if (arraySize <= 0)
				{
					TerrainManager.ResetTerrain();
				}
				else
				{
					UpdateCurrentStamp(true);
				}
			}
		}
		
		private void HandleStampOrderChange(int from, int to)
		{
			var minIndex = Mathf.Min(from, to);
			var currentIndex = TerrainManager.CurrentStampIndex;
			if (currentIndex == from)
			{
				currentIndex = to;
			}
			
			TerrainManager.CurrentStampIndex = minIndex;
			UpdateCurrentStamp(true);
			TerrainManager.CurrentStampIndex = currentIndex;
		}
		
		private VisualElement CreateSplatmapDataList(SceneTerrainStampData terrainStampData, SerializedProperty terrainLayersProperty)
		{
			var container = new VisualElement();
			container.AddToClassList("stamp__view");
			var terrainLayers = terrainStampData.TerrainLayerData.TerrainLayers;
			var listView = new ListView
			{
				reorderable = true,
				reorderMode = ListViewReorderMode.Animated,
				showAddRemoveFooter = false,
				showBoundCollectionSize = false,
				selectionType = SelectionType.Single,
				virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight
			};
			listView.BindProperty(terrainLayersProperty);
			listView.selectionChanged += objects =>
			{
				currentSelectedIndex = listView.selectedIndex;
				if (currentSelectedIndex < 0 || currentSelectedIndex >= terrainLayersProperty.arraySize) return;
				
				OnSplatmapSelectionChanged?.Invoke();
					
				CreateSplatmapEditor(terrainLayersProperty.GetArrayElementAtIndex(currentSelectedIndex));
			};
			listView.itemIndexChanged += HandleSplatmapOrderChange;
			container.Add(listView);

			var buttonContainer = new VisualElement();
			buttonContainer.AddToClassList("list_view_add_remove_footer");
			container.Add(buttonContainer);
			splatmapAddButton = new Button()
			{
				text = "Add"
			};
			splatmapAddButton.clicked += OnAdd;
			if (terrainLayers.Count >= 16)
			{
				splatmapAddButton.style.display = DisplayStyle.None;
			}
			buttonContainer.Add(splatmapAddButton);

			buttonContainer.Add(new Button(OnRemove)
			{
				text = "Remove"
			});

			// Unity terrains support at most 16 splat layers; surface that limit.
			splatmapCountLabel = new Label
			{
				tooltip = "Unity terrain splatmaps support up to 16 texture layers."
			};
			splatmapCountLabel.AddToClassList("splatmap__count__label");
			buttonContainer.Add(splatmapCountLabel);
			UpdateSplatmapCountLabel(terrainStampData);

			container.RegisterCallback<DragUpdatedEvent>(evt =>
			{
				if (DragAndDrop.objectReferences.Any(o => o is not Texture)) return;
					
				DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
				evt.StopPropagation();
				
				container.AddToClassList("object_dragging");
			});
			
			container.RegisterCallback<DragExitedEvent>(evt =>
			{
				EndDrag();
			});
			
			container.RegisterCallback<DragLeaveEvent>(evt =>
			{
				EndDrag();
			});
				
			container.RegisterCallback<DragPerformEvent>(evt =>
			{
				foreach (var objectReference in DragAndDrop.objectReferences)
				{
					if (objectReference is not Texture2D texture2D) continue;
						
					var terrainLayers = terrainStampData.TerrainLayerData.TerrainLayers;
					if (terrainLayers.Count >= 16)
					{
						Debug.LogWarning("Terrain Molder does not support more than 16 splatmap textures");
						continue;
					}

					terrainLayers.Add(new TerrainLayer(texture2D));
					TerrainManagerEditorHelpers.SaveTerrainStampData();
					UpdateTerrainSplatmapTextures();
					OnSplatmapCollectionSizeChanged?.Invoke();
					UpdateSplatmapCountLabel(terrainStampData);

					if (terrainLayers.Count >= 16)
					{
						if (splatmapAddButton != null)
						{
							splatmapAddButton.style.display = DisplayStyle.None;
						}
					}

					DragAndDrop.AcceptDrag();
					evt.StopPropagation();
				}
			});
			
			return container;
			
			void EndDrag()
			{
				if (container.ClassListContains("object_dragging"))
				{
					container.RemoveFromClassList("object_dragging");
				}
			}

			void OnAdd()
			{
				AssetBrowser.ShowAssetBrowser<Texture2D>(OnItemSelected);
				return;

				void OnItemSelected(Texture2D item)
				{
					if (item == null) return;
						
					terrainLayers.Add(new TerrainLayer(item));
					TerrainManagerEditorHelpers.SaveTerrainStampData();

					UpdateTerrainSplatmapTextures();

					OnSplatmapCollectionSizeChanged?.Invoke();
					UpdateSplatmapCountLabel(terrainStampData);

					if (terrainLayers.Count >= 16)
					{
						splatmapAddButton.style.display = DisplayStyle.None;
					}
				}
			}

			void OnRemove()
			{
				var selectedIndex = listView.selectedIndex;
				var indexToRemove = selectedIndex < 0 || selectedIndex >= terrainLayersProperty.arraySize ? terrainLayersProperty.arraySize - 1 : selectedIndex;
				if (indexToRemove >= 0 && indexToRemove < terrainLayers.Count)
				{
					terrainLayers.RemoveAt(indexToRemove);
					TerrainManagerEditorHelpers.SaveTerrainStampData();
				}

				if (selectedIndex == indexToRemove)
				{
					EmptySplatmapEditor();
				}
					
				UpdateTerrainSplatmapTextures();

				OnSplatmapCollectionSizeChanged?.Invoke();
				UpdateSplatmapCountLabel(terrainStampData);

				if (terrainLayers.Count < 16)
				{
					splatmapAddButton.style.display = DisplayStyle.Flex;
				}
			}
		}

		private void UpdateSplatmapCountLabel(SceneTerrainStampData terrainStampData)
		{
			if (splatmapCountLabel == null) return;

			var count = terrainStampData.TerrainLayerData.TerrainLayers.Count;
			splatmapCountLabel.text = $"{count} / 16 layers";
			splatmapCountLabel.EnableInClassList("splatmap__count__label--full", count >= 16);
		}

		private void HandleSplatmapOrderChange(int _, int __)
		{
			UpdateTerrainSplatmapTextures();
		}

		private VisualElement CreateBiomesPage(SceneTerrainStampData terrainStampData)
		{
			var rootContainer = new VisualElement();
			{
				var serializedObject = new SerializedObject(terrainStampData);
				var biomesProperty = serializedObject.FindProperty("<Biomes>k__BackingField");

				rootContainer.Add(CreateBiomesList(terrainStampData, biomesProperty));

				biomeEditorContainer = new ScrollView
				{
					horizontalScrollerVisibility = ScrollerVisibility.AlwaysVisible
				};
				biomeEditorContainer.AddToClassList("stamp__editor__container");
				biomeEditorContainer.AddToClassList("stamp__editor__container--fill");
				rootContainer.Add(biomeEditorContainer);
				EmptyBiomeEditor();
			}
			rootContainer.AddToClassList("root__container");

			return rootContainer;
		}

		private VisualElement CreateBiomesList(SceneTerrainStampData terrainStampData, SerializedProperty biomesProperty)
		{
			var container = new VisualElement();
			container.AddToClassList("stamp__view");
			var biomesListView = new ListView
			{
				reorderable = true,
				reorderMode = ListViewReorderMode.Animated,
				showAddRemoveFooter = false,
				showBoundCollectionSize = false,
				selectionType = SelectionType.Single,
				virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight
			};
			biomesListView.BindProperty(biomesProperty);
			biomesListView.selectionChanged += _ =>
			{
				var index = biomesListView.selectedIndex;
				if (index < 0 || index >= biomesProperty.arraySize) return;

				CreateBiomeEditor(biomesProperty.GetArrayElementAtIndex(index));
			};
			container.Add(biomesListView);

			var buttonContainer = new VisualElement();
			buttonContainer.AddToClassList("list_view_add_remove_footer");
			container.Add(buttonContainer);

			buttonContainer.Add(new Button(OnAdd)
			{
				text = "Add"
			});
			buttonContainer.Add(new Button(OnRemove)
			{
				text = "Remove"
			});

			return container;

			void OnAdd()
			{
				terrainStampData.Biomes.Add(new Biome($"Biome {terrainStampData.Biomes.Count + 1}"));
				TerrainManagerEditorHelpers.SaveTerrainStampData();
			}

			void OnRemove()
			{
				var selectedIndex = biomesListView.selectedIndex;
				var indexToRemove = selectedIndex < 0 || selectedIndex >= terrainStampData.Biomes.Count
					? terrainStampData.Biomes.Count - 1
					: selectedIndex;
				if (indexToRemove >= 0 && indexToRemove < terrainStampData.Biomes.Count)
				{
					terrainStampData.Biomes.RemoveAt(indexToRemove);
					TerrainManagerEditorHelpers.SaveTerrainStampData();
				}

				EmptyBiomeEditor();
			}
		}

		private void CreateBiomeEditor(SerializedProperty biomeProperty)
		{
			ClearBiomeEditor();

			var nameProp = biomeProperty.FindPropertyRelative("<Name>k__BackingField");
			var rulesProp = biomeProperty.FindPropertyRelative("<TextureRules>k__BackingField");

			biomeEditorContainer.Add(UiHelpers.CreateHeader("Biome"));
			biomeEditorContainer.Add(nameProp.CreatePropertyField());
			biomeEditorContainer.Add(UiHelpers.CreateSeparator());

			biomeEditorContainer.Add(UiHelpers.CreateHeader("Texture Rules"));
			var rulesField = rulesProp.CreatePropertyField();
			RegisterStampFieldCallback(rulesField, RefreshAllStamps);
			biomeEditorContainer.Add(rulesField);

			return;

			static void RefreshAllStamps()
			{
				// Biome rules can affect many stamps, so refresh everything.
				if (TerrainManager.LiveModeFieldActive())
				{
					_ = TerrainManager.UpdateAllStamps(true);
				}
			}
		}

		private void ClearBiomeEditor() => biomeEditorContainer?.Clear();

		private void EmptyBiomeEditor()
		{
			if (biomeEditorContainer == null)
			{
				return;
			}

			ClearBiomeEditor();
			biomeEditorContainer.Add(UiHelpers.CreateBlank("d_FilterByLabel", "No biome chosen",
				"Pick a biome on the left to set which layers it paints and where it reaches."));
		}
		
		private void ClearStampEditor()
		{
			stampEditorContainer.Clear();
			if (textureRulesContainer != null)
			{
				textureRulesContainer.Clear();
				textureRulesContainer.style.display = DisplayStyle.None;
			}
		}

		/// <summary>Clears the pane and has it say what it is waiting for.</summary>
		private void EmptyStampEditor()
		{
			ClearStampEditor();
			stampEditorContainer.Add(UiHelpers.CreateBlank("Terrain Icon", "No stamp chosen",
				"Pick one on the left to set where it sits, how big it is and how it blends. Add makes a new one."));
		}

		private void CreateSplatmapEditor(SerializedProperty splatmapDataProperty)
		{
			ClearSplatmapEditor();
			var (element, fields) = splatmapDataProperty.DrawFields();
			splatmapEditorContainer.Add(UiHelpers.Classed(element, "tm__card"));

			// Layer changes rebuild the terrain layer map when Live Field Updates is
			// enabled; texture swaps always refresh the list thumbnails.
			foreach (var field in fields)
			{
				var isDiffuseTexture = field.name == "<DiffuseTexture>k__BackingField";
				RegisterStampFieldCallback(field, () =>
				{
					if (isDiffuseTexture)
					{
						OnCurrentSplatmapTextureChanged?.Invoke();
					}
					if (TerrainManager.LiveModeFieldActive())
					{
						UpdateTerrainSplatmapTextures();
					}
				});
			}
		}

		private void ClearSplatmapEditor() => splatmapEditorContainer.Clear();

		private void EmptySplatmapEditor()
		{
			ClearSplatmapEditor();
			splatmapEditorContainer.Add(UiHelpers.CreateBlank("Texture Icon", "No layer chosen",
				"Pick a terrain layer on the left to set its texture, its tiling and the rules that paint it."));
		}
	}
}