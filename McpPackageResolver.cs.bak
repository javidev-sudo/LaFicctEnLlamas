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
            try
            {
                FicctDashboardWindow.EnsureSceneOpenAndIsolate2D();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SceneSync] Auto-open scene note: {ex.Message}");
            }
        }
    }
}
