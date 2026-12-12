using UnityEditor;
using UnityEngine;

namespace FicctModulo236.Editor
{
    [InitializeOnLoad]
    public static class McpPackageResolver
    {
        static McpPackageResolver()
        {
            EditorApplication.delayCall += TriggerSceneSync;
        }

        private static void TriggerSceneSync()
        {
            // No tocar la escena al entrar/salir de Play.
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            try
            {
                // Antes llamaba a EnsureSceneOpenAndIsolate2D(), que desactivaba
                // ExteriorShell, UpperFloors y UpperFloorSlabs en cada carga del editor
                // (edificio sin paredes, solo escaleras flotando). Ahora se abre la
                // escena con el edificio completo. Para aislar un piso a mano:
                // menú FICCT > Planta Baja / Pisos Superiores > Aislar ...
                FicctDashboardWindow.EnsureSceneOpen();
                FicctSceneGenerator.RestoreFullBuilding3D();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SceneSync] Auto-open scene note: {ex.Message}");
            }
        }
    }
}
