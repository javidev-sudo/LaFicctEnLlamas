using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using FicctModulo236.Architecture;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Interactive Unity Editor Window for FICCT Módulo 236 development.
    /// Provides one-click controls for:
    /// - 2D Top-Down Floor Plan editing and isolation (Planta Baja).
    /// - Full 3D Building restoration.
    /// - Deterministic procedural reconstruction (10cm grid contract).
    /// - Horror atmosphere filter (URP post-processing only).
    /// - Fast navigation and inspection of all 9 Planta Baja zones.
    /// - Quick launch for ProBuilder tools.
    /// </summary>
    public sealed class FicctDashboardWindow : EditorWindow
    {
        private Vector2 _scrollPos;
        private int _selectedFloorTab = 0;
        private readonly string[] _floorTabNames = { "PB (P0)", "Piso 1", "Piso 2", "Piso 3", "Piso 4" };
        private bool _showZoneList = true;
        private bool _showToolStatus = true;

        [MenuItem("FICCT/Tablero de Control Modulo 236", priority = 0)]
        [MenuItem("Window/FICCT/Tablero Modulo 236 (Planta Baja 2D)", priority = 100)]
        public static void OpenWindow()
        {
            var windows = Resources.FindObjectsOfTypeAll<FicctDashboardWindow>();
            for (int i = 1; i < windows.Length; i++)
            {
                windows[i].Close();
            }

            var window = windows.Length > 0 ? windows[0] : GetWindow<FicctDashboardWindow>("Módulo 236 FICCT");
            window.minSize = new Vector2(340, 500);
            window.position = new Rect(790, 80, 360, 680);
            window.Show();
        }

        [MenuItem("FICCT/Herramientas/Silenciar y Detener Conexion MCP", priority = 200)]
        public static void SilenceMcpErrorsIfDisconnected()
        {
            try
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                foreach (var asm in assemblies)
                {
                    if (asm.GetName().Name == "com.ivanmurzak.unity.mcp")
                    {
                        var pluginType = asm.GetType("com.IvanMurzak.McpPlugin.Editor.UnityMcpPluginEditor");
                        if (pluginType != null)
                        {
                            var hasInstProp = pluginType.GetProperty("HasInstance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                            bool hasInst = (bool)(hasInstProp?.GetValue(null) ?? false);
                            if (hasInst)
                            {
                                var instProp = pluginType.GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                                var inst = instProp?.GetValue(null);
                                var discMethod = inst?.GetType().GetMethod("DisconnectImmediate", System.Type.EmptyTypes);
                                discMethod?.Invoke(inst, null);
                            }
                        }

                        var serverMgrType = asm.GetType("com.IvanMurzak.McpPlugin.Editor.McpServerManager");
                        if (serverMgrType != null)
                        {
                            var stopMethod = serverMgrType.GetMethod("StopServer", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                            stopMethod?.Invoke(null, new object[] { true });
                        }
                        break;
                    }
                }
            }
            catch
            {
                // Non-intrusive silence
            }
        }

        private void OnGUI()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            DrawHeader();
            EditorGUILayout.Space(8);

            DrawSceneViewModes();
            EditorGUILayout.Space(8);

            DrawAtmosphereAndFilter();
            EditorGUILayout.Space(8);

            DrawProceduralReconstruction();
            EditorGUILayout.Space(8);

            DrawZoneQuickSelector();
            EditorGUILayout.Space(8);

            DrawArchitectureAndToolsStatus();

            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("FICCT - UAGRM | MÓDULO 236", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Arquitectura Determinista & Horror Psicológico", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Contrato Cuadrícula: 10 cm (0.10m) | Bandas Desacopladas", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawSceneViewModes()
        {
            EditorGUILayout.LabelField("VISTA DE ESCENA Y EDICIÓN POR PISOS (2D / 3D)", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.LabelField("Aislar Nivel en Modo Plano 2D (Ortográfico):", EditorStyles.miniLabel);
            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.2f, 0.7f, 0.3f);
            for (int f = 0; f < BuildingSpec.FloorCount; f++)
            {
                if (GUILayout.Button(f == 0 ? "PB" : $"P{f}", GUILayout.Height(30)))
                {
                    EnsureSceneOpen();
                    _selectedFloorTab = f;
                    FicctSceneGenerator.IsolateFloor2D(f);
                    FocusOnObject(f == 0 ? "PB_01_Vestibulo_Ingreso" : $"F{f}_01_Mirador_Lounge");
                }
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4);

            if (GUILayout.Button("🏢 Restaurar Vista 3D Completa del Edificio", GUILayout.Height(26)))
            {
                EnsureSceneOpen();
                FicctSceneGenerator.RestoreFullBuilding3D();
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawAtmosphereAndFilter()
        {
            EditorGUILayout.LabelField("ATMÓSFERA Y TONO (FILTRO DE TERROR)", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.HelpBox("El filtro de terror opera exclusivamente mediante post-proceso URP (ACES, viñeta, aberración cromática, tono frío desaturado) sin alterar materiales base ni oscurecer la vista de trabajo.", MessageType.Info);

            GUI.backgroundColor = new Color(0.85f, 0.4f, 0.3f);
            if (GUILayout.Button("👻 Aplicar / Actualizar Filtro de Terror (URP)", GUILayout.Height(28)))
            {
                FicctUrpPipelineSetup.ApplyHorrorPostProcessFilter();
                Debug.Log("[FICCT] Filtro de terror aplicado sobre el perfil URP.");
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndVertical();
        }

        private void DrawProceduralReconstruction()
        {
            EditorGUILayout.LabelField("GENERACIÓN PROCEDURAL DETERMINISTA", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (GUILayout.Button("🔨 Reconstruir Escena Completa (Reglas RULES.md)", GUILayout.Height(30)))
            {
                if (EditorUtility.DisplayDialog("Reconstruir Escena Módulo 236",
                    "Esta acción regenerará la escena completa basándose en la cuadrícula de 10 cm y los contratos C#. ¿Continuar?", "Sí, reconstruir", "Cancelar"))
                {
                    FicctSceneGenerator.BuildAndSaveScene();
                }
            }

            if (GUILayout.Button("🛠️ Abrir Ventana ProBuilder", GUILayout.Height(24)))
            {
                EditorApplication.ExecuteMenuItem("Tools/ProBuilder/ProBuilder Window");
            }

            if (GUILayout.Button("🧪 Ejecutar Auditoría Arquitectónica y Sanity Tests", GUILayout.Height(24)))
            {
                FicctSanityTest.RunAllSanityTests();
            }

            if (GUILayout.Button("🚀 Reconstruir y Compilar Standalone Linux (F7)", GUILayout.Height(26)))
            {
                FicctSceneGenerator.BuildSceneAndLinuxPlayer();
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawZoneQuickSelector()
        {
            _showZoneList = EditorGUILayout.Foldout(_showZoneList, "Navegador de Zonas y Aulas por Nivel", true);
            if (!_showZoneList) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            _selectedFloorTab = GUILayout.Toolbar(_selectedFloorTab, _floorTabNames);
            EditorGUILayout.Space(4);

            switch (_selectedFloorTab)
            {
                case 0:
                    DrawZoneButton("PB_01_Vestibulo_Ingreso", "01. Vestíbulo Ingreso (Z: 0 a 13.5m)");
                    DrawZoneButton("PB_02_Escaleras_Y_Oficina", "02. Escaleras y Oficina PB");
                    DrawZoneButton("PB_03_Ascensores_Lobby", "03. Ascensores Lobby PB");
                    DrawZoneButton("PB_04_Atencion_Al_Estudiante", "04. Atención al Estudiante");
                    DrawZoneButton("PB_05_Gran_Biblioteca", "05. Gran Biblioteca FICCT");
                    DrawZoneButton("PB_06_Galeria_Abierta_Derecha", "06. Galería Derecha Semi-Exterior");
                    DrawZoneButton("PB_07_Centro_Interno", "07. Centro Interno de Estudiantes");
                    DrawZoneButton("PB_08_Snack_FICCT", "08. Snack FICCT / Cafetería");
                    DrawZoneButton("PB_09_MiniPasillo_Trasero", "09. Pasillo Trasero & Batería Baños");
                    break;

                case 1:
                    DrawZoneButton("F1_01_Balcon_Frontal", "01. Balcón Frontal Vidriado");
                    DrawZoneButton("F1_02_Escaleras_Principal", "02. Escaleras Tramo 1-2");
                    DrawZoneButton("F1_03_Ascensores_Lobby", "03. Ascensores Piso 1");
                    DrawZoneButton("F1_05_Pasillo_Central", "05. Pasillo Central (Desk & Accent)");
                    DrawZoneButton("Room_236-12", "Aula 236-12 (Izq Bay 0)");
                    DrawZoneButton("Room_236-14", "Aula 236-14 (Izq Bay 1)");
                    DrawZoneButton("Room_236-16", "Aula 236-16 (Izq Bay 2)");
                    DrawZoneButton("Room_236-11", "Aula 236-11 (Der Bay 0)");
                    DrawZoneButton("Room_236-13", "Auditorio FICCT (Aula 15)");
                    DrawZoneButton("Room_236-15", "Aula 236-15 (Der Bay 2)");
                    DrawZoneButton("Bathroom_Left_F1", "Batería Baños Varones P1");
                    DrawZoneButton("Bathroom_Right_F1", "Batería Baños Damas P1");
                    break;

                case 2:
                    DrawZoneButton("F2_01_Mirador_Lounge", "01. Mirador Lounge P2");
                    DrawZoneButton("F2_05_Pasillo_Central", "05. Pasillo Central P2");
                    DrawZoneButton("Room_236-22", "Aula 236-22 (Izq Bay 0)");
                    DrawZoneButton("Room_236-24", "Aula 236-24 (Izq Bay 1)");
                    DrawZoneButton("Room_236-26", "Aula 236-26 (Izq Bay 2)");
                    DrawZoneButton("Room_236-21", "Aula 236-21 (Der Bay 0)");
                    DrawZoneButton("Room_236-23", "Aula 236-23 (Der Bay 1)");
                    DrawZoneButton("Room_236-25", "Aula 236-25 (Der Bay 2)");
                    DrawZoneButton("Bathroom_Left_F2", "Batería Baños Varones P2");
                    DrawZoneButton("Bathroom_Right_F2", "Batería Baños Damas P2");
                    break;

                case 3:
                    DrawZoneButton("F3_01_Mirador_Lounge", "01. Mirador Lounge P3");
                    DrawZoneButton("F3_05_Pasillo_Central", "05. Pasillo Central P3");
                    DrawZoneButton("Room_236-32", "Aula 236-32 (Izq Bay 0)");
                    DrawZoneButton("Room_236-34", "Aula 236-34 (Izq Bay 1)");
                    DrawZoneButton("Room_236-36", "Aula 236-36 (Izq Bay 2)");
                    DrawZoneButton("Room_236-31", "Aula 236-31 (Der Bay 0)");
                    DrawZoneButton("Room_236-33", "Aula 236-33 (Der Bay 1)");
                    DrawZoneButton("Room_236-35", "Aula 236-35 (Der Bay 2)");
                    DrawZoneButton("Bathroom_Left_F3", "Batería Baños Varones P3");
                    DrawZoneButton("Bathroom_Right_F3", "Batería Baños Damas P3");
                    break;

                case 4:
                    DrawZoneButton("F4_01_Mirador_Lounge", "01. Mirador Lounge P4");
                    DrawZoneButton("F4_05_Pasillo_Central", "05. Portal & Pasillo Labs");
                    DrawZoneButton("Room_236-42", "Aula 236-42 (Mesas Madera)");
                    DrawZoneButton("Room_LAB-44", "LAB-44 Redes & Seguridad");
                    DrawZoneButton("Room_LAB-46", "LAB-46 Inteligencia Artificial");
                    DrawZoneButton("Room_LAB-41", "LAB-41 Arquitectura Software");
                    DrawZoneButton("Room_LAB-43", "LAB-43 Base de Datos");
                    DrawZoneButton("Room_LAB-45", "LAB-45 Robótica & Hardware");
                    DrawZoneButton("Bathroom_Left_F4", "Batería Baños Varones P4");
                    DrawZoneButton("Room_Server_F4", "Data Center & Servidores FICCT");
                    break;
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawZoneButton(string objectName, string label)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, EditorStyles.miniLabel);
            if (GUILayout.Button("Foco", GUILayout.Width(50)))
            {
                FocusOnObject(objectName);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawArchitectureAndToolsStatus()
        {
            _showToolStatus = EditorGUILayout.Foldout(_showToolStatus, "Ecosistema de Herramientas Conectadas", true);
            if (!_showToolStatus) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("• glb-buildings-skill: CLI activa (~/.local/bin/buildings)", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("• Unity-MCP Server: Escuchando en http://localhost:27911", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("• ProBuilder: 6.1.3 nativo UPM instalado", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("• ProceduralToolkit: Registrado en .tools/", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("• SabreCSG: Repositorio en .tools/SabreCSG/", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("• io.realvirtual.mcp: Auditoría visual en .tools/io.realvirtual.mcp/", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        public static void EnsureSceneOpenAndIsolate2D()
        {
            EnsureSceneOpen();
            FicctSceneGenerator.IsolatePlantaBaja2D();

            var pbObj = GameObject.Find("Floor_0_PlantaBaja");
            if (pbObj != null)
            {
                Selection.activeGameObject = pbObj;
                EditorGUIUtility.PingObject(pbObj);
            }

            // Close extra duplicate SceneView windows if any
            if (SceneView.sceneViews != null && SceneView.sceneViews.Count > 1)
            {
                for (int i = 1; i < SceneView.sceneViews.Count; i++)
                {
                    ((SceneView)SceneView.sceneViews[i]).Close();
                }
            }

            var sceneView = SceneView.lastActiveSceneView ?? (SceneView.sceneViews != null && SceneView.sceneViews.Count > 0 ? (SceneView)SceneView.sceneViews[0] : EditorWindow.GetWindow<SceneView>());
            if (sceneView != null)
            {
                sceneView.Show();
                sceneView.orthographic = true;
                sceneView.in2DMode = false;
                sceneView.pivot = new Vector3(0f, 0f, 24.5f);
                sceneView.rotation = Quaternion.Euler(90f, 0f, 0f);
                sceneView.size = 32f;
                sceneView.LookAt(sceneView.pivot, sceneView.rotation, sceneView.size);
                sceneView.Repaint();
                sceneView.Focus();
            }
            Debug.Log("[FICCT] Planta Baja cargada y enfocada en modo 2D ortográfico superior.");
        }

        [MenuItem("FICCT/Layout/Restablecer Disposicion Acoplada Limpia", priority = 10)]
        public static void ResetToDefaultLayout()
        {
            EditorApplication.ExecuteMenuItem("Window/Layouts/Default");
            EditorApplication.delayCall += () =>
            {
                DockSceneAndDashboard();
                EnsureSceneOpenAndIsolate2D();
            };
        }

        public static void DockSceneAndDashboard()
        {
            try
            {
                // 1. Close any duplicate FicctDashboardWindow instances
                var allDashboards = Resources.FindObjectsOfTypeAll<FicctDashboardWindow>();
                for (int i = 1; i < allDashboards.Length; i++)
                {
                    allDashboards[i].Close();
                }

                var dashboard = allDashboards.Length > 0 ? allDashboards[0] : GetWindow<FicctDashboardWindow>("Módulo 236 FICCT");

                // 2. Dock dashboard into the bottom panel (with Console or Project window) so SceneView is unobstructed
                var consoleType = typeof(EditorWindow).Assembly.GetType("UnityEditor.ConsoleWindow");
                var consoleWindow = consoleType != null ? EditorWindow.GetWindow(consoleType) : null;

                if (consoleWindow != null && dashboard != null)
                {
                    var parentField = typeof(EditorWindow).GetField("m_Parent", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    var consoleParent = parentField?.GetValue(consoleWindow);
                    if (consoleParent != null)
                    {
                        var addTabMethod = consoleParent.GetType().GetMethod("AddTab", new Type[] { typeof(EditorWindow), typeof(bool) })
                                           ?? consoleParent.GetType().GetMethod("AddTab", new Type[] { typeof(EditorWindow) });
                        if (addTabMethod != null)
                        {
                            var parameters = addTabMethod.GetParameters().Length == 2 ? new object[] { dashboard, true } : new object[] { dashboard };
                            addTabMethod.Invoke(consoleParent, parameters);
                        }
                    }
                }

                // 3. Keep primary SceneView focused and close duplicates
                if (SceneView.sceneViews != null && SceneView.sceneViews.Count > 1)
                {
                    for (int i = 1; i < SceneView.sceneViews.Count; i++)
                    {
                        ((SceneView)SceneView.sceneViews[i]).Close();
                    }
                }
                var sceneView = SceneView.lastActiveSceneView ?? (SceneView.sceneViews != null && SceneView.sceneViews.Count > 0 ? (SceneView)SceneView.sceneViews[0] : EditorWindow.GetWindow<SceneView>());
                if (sceneView != null)
                {
                    sceneView.Focus();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FICCT] Auto-dock fallback: {ex.Message}");
            }
        }

        public static void EnsureSceneOpen()
        {
            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != FicctSceneGenerator.ScenePath)
            {
                if (System.IO.File.Exists(FicctSceneGenerator.ScenePath))
                {
                    EditorSceneManager.OpenScene(FicctSceneGenerator.ScenePath, OpenSceneMode.Single);
                }
                else
                {
                    FicctSceneGenerator.BuildAndSaveScene();
                }
            }
        }

        public static void FocusOnObject(string objectName)
        {
            EnsureSceneOpen();
            var target = GameObject.Find(objectName);
            if (target != null)
            {
                Selection.activeGameObject = target;
                EditorGUIUtility.PingObject(target);

                // Close extra duplicate SceneView windows if any
                if (SceneView.sceneViews != null && SceneView.sceneViews.Count > 1)
                {
                    for (int i = 1; i < SceneView.sceneViews.Count; i++)
                    {
                        ((SceneView)SceneView.sceneViews[i]).Close();
                    }
                }

                var sceneView = SceneView.lastActiveSceneView ?? (SceneView.sceneViews != null && SceneView.sceneViews.Count > 0 ? (SceneView)SceneView.sceneViews[0] : EditorWindow.GetWindow<SceneView>());
                if (sceneView != null)
                {
                    sceneView.orthographic = true;
                    sceneView.in2DMode = false;
                    sceneView.rotation = Quaternion.Euler(90f, 0f, 0f);

                    var renderers = target.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0)
                    {
                        Bounds bounds = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++)
                        {
                            bounds.Encapsulate(renderers[i].bounds);
                        }
                        sceneView.pivot = bounds.center;
                        sceneView.size = Mathf.Max(bounds.size.x, bounds.size.z) * 1.35f;
                        sceneView.LookAt(sceneView.pivot, sceneView.rotation, sceneView.size);
                    }
                    else
                    {
                        sceneView.FrameSelected();
                    }

                    sceneView.Repaint();
                    sceneView.Focus();
                }
                Debug.Log($"[FICCT] Foco en zona: {objectName}");
            }
            else
            {
                Debug.LogWarning($"[FICCT] No se encontró el GameObject '{objectName}' en la jerarquía activa.");
            }
        }
    }
}
