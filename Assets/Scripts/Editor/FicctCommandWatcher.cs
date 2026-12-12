using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FicctModulo236.Editor
{
    [InitializeOnLoad]
    public static class FicctCommandWatcher
    {
        private const string TriggerFile = "Temp/ficct_command.txt";
        private const string ResultFile = "Temp/ficct_command_result.txt";

        static FicctCommandWatcher()
        {
            EditorApplication.update += Update;
        }

        private static void Update()
        {
            if (!File.Exists(TriggerFile)) return;

            string cmd = "";
            try
            {
                cmd = File.ReadAllText(TriggerFile).Trim();
                File.Delete(TriggerFile);
            }
            catch
            {
                return;
            }

            Debug.Log($"[FICCT-Watcher] Executing command from watcher: '{cmd}'");
            string result = "UNKNOWN";

            try
            {
                switch (cmd)
                {
                    case "build":
                        FicctSceneGenerator.BuildSceneAndLinuxPlayer();
                        result = "SUCCESS:build";
                        break;
                    case "generate":
                        FicctSceneGenerator.BuildAndSaveScene();
                        result = "SUCCESS:generate";
                        break;
                    case "test":
                        FicctSanityTest.RunAllSanityTests();
                        result = "SUCCESS:test";
                        break;
                    case "all":
                        FicctSanityTest.RunAllSanityTests();
                        FicctSceneGenerator.BuildSceneAndLinuxPlayer();
                        result = "SUCCESS:all";
                        break;
                    default:
                        result = $"ERROR:Unknown command {cmd}";
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FICCT-Watcher] Command '{cmd}' failed: {ex}");
                result = $"FAIL:{ex.Message}";
            }
            finally
            {
                File.WriteAllText(ResultFile, result);
                Debug.Log($"[FICCT-Watcher] Command finished with result: {result}");
            }
        }
    }
}
