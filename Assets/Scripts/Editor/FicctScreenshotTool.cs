using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FicctModulo236.Editor
{
    public static class FicctScreenshotTool
    {
        private static string OutputDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../Screenshots/ModelRenders"));

        [MenuItem("FICCT/Rebuild and Capture Screenshots _F5")]
        public static void RebuildAndCaptureAll()
        {
            FicctSceneGenerator.BuildAndSaveScene();
            CaptureAll();
        }

        [MenuItem("FICCT/Capture Reference Screenshots")]
        public static void CaptureAll()
        {
            EditorSceneManager.OpenScene(FicctSceneGenerator.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(OutputDir);

            // Disable player object and camera so only our render camera runs cleanly
            var playerCam = GameObject.Find("MainCamera");
            if (playerCam != null) playerCam.SetActive(false);
            var playerObj = GameObject.Find("Player_FirstPerson");
            if (playerObj != null) playerObj.SetActive(false);

            var camObj = new GameObject("ScreenshotCam");
            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            cam.fieldOfView = 55f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.58f, 0.76f, 0.94f);
            FicctUrpPipelineSetup.ConfigureCameraForUrp(cam);

            // Warm up URP shader/lighting buffers and refresh reflection probes before capturing
            foreach (var probe in Object.FindObjectsOfType<ReflectionProbe>())
            {
                probe.RenderProbe();
            }

            cam.transform.position = new Vector3(25f, 3.8f, -14f);
            cam.transform.LookAt(new Vector3(0f, 9.5f, 15f));
            cam.Render();

            // 1. Facade 3/4 front-right view (corresponds to real photo 58 & 01)
            RenderShot(cam, "render_01_facade_front_right.png", new Vector3(25f, 3.8f, -14f), new Vector3(0f, 9.5f, 15f), 1280, 800);

            // 2. Front portico & entrance (corresponds to real photo 02)
            RenderShot(cam, "render_02_front_portico_balcony.png", new Vector3(0f, 2.0f, -14.0f), new Vector3(0f, 6.2f, 0f), 1000, 1200);

            // 2b. Floor 1 expanded balcony interior: study stations, wooden benches, columns, circuit mural (corresponds to real photos 15, 16)
            RenderShot(cam, "render_02b_balcony_floor1_interior.png", new Vector3(-6.2f, 3.7f + 1.6f, -1.8f), new Vector3(2.5f, 3.7f + 1.4f, 1.8f), 1280, 800);

            // 3. Covered walkway looking down canopy towards street (corresponds to real photos 53 & 54)
            RenderShot(cam, "render_03_plaza_walkway_canopy.png", new Vector3(20.2f, 1.7f, 34.0f), new Vector3(20.2f, 1.6f, -6.0f), 1280, 800);

            // 4. Study tables, benches and tall palms looking across open west plaza (corresponds to real photos 66 & 67)
            RenderShot(cam, "render_04_plaza_study_tables_palms.png", new Vector3(-12.0f, 1.8f, 8.0f), new Vector3(-20.0f, 2.2f, 28.0f), 1280, 800);

            // 5. Rear plaza towards futsal court fence & satellite dish (corresponds to real photos 68 & 70)
            RenderShot(cam, "render_05_plaza_sports_fence_rear.png", new Vector3(-11.5f, 1.7f, 22.0f), new Vector3(-26.0f, 2.0f, 38.0f), 1280, 800);

            // 6. View across road towards Building 225 (corresponds to real photo 55)
            RenderShot(cam, "render_06_plaza_building_225_view.png", new Vector3(-14.0f, 1.7f, -4.0f), new Vector3(-10.0f, 3.5f, -25.0f), 1280, 800);

            // 7. Ground floor open right gallery looking down colonnade (corresponds to real photos 18, 34, 36, 65)
            RenderShot(cam, "render_07_right_gallery_pb.png", new Vector3(9.20f, 1.65f, 15.0f), new Vector3(9.20f, 1.65f, 38.0f), 1280, 800);

            // --- INTERIORS 1:1 RECONSTRUCTION SHOTS ---
            // 8. Ground floor atrium lobby (corresponds to real photos 32, 33, 35)
            RenderShot(cam, "render_08_ground_lobby_atrium.png", new Vector3(0.40f, 1.65f, 4.50f), new Vector3(0.80f, 1.85f, 13.50f), 1280, 800);

            // 9. Ground floor student service counter & queue TV (corresponds to real photo 37)
            RenderShot(cam, "render_09_ground_service_counter.png", new Vector3(0.80f, 1.80f, 9.80f), new Vector3(0.80f, 2.25f, 13.41f), 1280, 800);

            // 10. Ground floor snack kiosk storefront, cooler & counter from rear hallway (corresponds to real photo 63)
            RenderShot(cam, "render_10_ground_snack_kiosk.png", new Vector3(3.20f, 1.65f, 47.8f), new Vector3(3.20f, 1.50f, 44.5f), 1280, 800);

            // 10b. Ground floor Centro Interno glazed storefront & rear hallway (corresponds to real photo 69)
            RenderShot(cam, "render_10b_ground_centro_interno.png", new Vector3(-3.50f, 1.65f, 48.0f), new Vector3(-4.50f, 1.55f, 44.5f), 1280, 800);

            // 11. Ground floor library entrance, sign, security gates from right gallery (corresponds to real photos 56, 57, 61, 62)
            RenderShot(cam, "render_11_ground_library.png", new Vector3(9.50f, 1.65f, 19.5f), new Vector3(7.45f, 2.10f, 24.5f), 1280, 800);

            // 11b. Inside library: study tables, chairs, book stacks (corresponds to real photo 60)
            RenderShot(cam, "render_11b_ground_library_interior.png", new Vector3(4.50f, 1.65f, 22.0f), new Vector3(-2.50f, 1.40f, 32.0f), 1280, 800);

            // 12. Standard classroom whiteboard, projector, blue arm-desks, AC, curtains (corresponds to real photos 08, 09, 10, 44)
            RenderShot(cam, "render_12_classroom_whiteboard_desks.png", new Vector3(-4.5f, 3.7f + 1.6f, 30.5f), new Vector3(-5.5f, 3.7f + 1.6f, 22.0f), 1280, 800);

            // 13. Auditorium stage, podium, projection screen, flags in Floor 4 (corresponds to real photo 46)
            RenderShot(cam, "render_13_auditorium_stage_flags.png", new Vector3(0.0f, 14.8f + 1.65f, 4.6f), new Vector3(0.0f, 14.8f + 1.25f, -2.6f), 1280, 800);

            // 13b. Auditorium 3/4 view: presidential table, lectern, flags, seating (corresponds to real photo 46)
            RenderShot(cam, "render_13b_auditorium_closeup_stage.png", new Vector3(4.2f, 14.8f + 1.60f, 1.2f), new Vector3(-2.0f, 14.8f + 1.15f, -2.6f), 1280, 800);

            // 14. Floor 4 computer lab with PC workstations, monitors, blue chairs (corresponds to real photos 47, 48, 49, 52)
            RenderShot(cam, "render_14_computer_lab_floor4.png", new Vector3(-3.2f, 14.8f + 1.6f, 20.5f), new Vector3(-7.5f, 14.8f + 1.4f, 12.0f), 1280, 800);

            // 14b. Floor 4 entrance portal: Aluminum framing, double swinging glazed doors, transom glass, PISO #4 wall sign (photo 49)
            RenderShot(cam, "render_14b_floor4_entrance_portal.png", new Vector3(0.0f, 14.8f + 1.55f, 8.50f), new Vector3(0.0f, 14.8f + 1.55f, 13.00f), 1280, 800);

            // 15. Corridor lime green study wall, tables, water fountain, fire cabinet (corresponds to real photos 20, 24, 27, 28)
            RenderShot(cam, "render_15_corridor_lime_green_study.png", new Vector3(0.0f, 7.4f + 1.6f, 22.0f), new Vector3(0.8f, 7.4f + 1.6f, 32.0f), 1280, 800);

            // 16. Main staircase and Ground Floor office under stair (corresponds to real photo 41)
            RenderShot(cam, "render_16_main_staircase_granite.png", new Vector3(-0.90f, 1.65f, 6.20f), new Vector3(-4.80f, 1.85f, 9.00f), 1280, 800);

            // 16b. Monolithic concrete stair structure, stringers and landing support columns (corresponds to real photo 47)
            RenderShot(cam, "render_16b_stair_monolithic_structure.png", new Vector3(-2.80f, 0.90f, 11.0f), new Vector3(-5.60f, 2.30f, 8.50f), 1280, 800);

            // 17. Elevator lobby with dual doors, call panel, interior cab (corresponds to real photos 21, 30, 40, 43)
            RenderShot(cam, "render_17_elevator_lobby_and_cab.png", new Vector3(-0.40f, 1.60f, 8.55f), new Vector3(3.45f, 1.60f, 8.55f), 1280, 800);

            // 18. Restroom with granite vanity counter, washbasins, urinals (corresponds to real photo 22)
            RenderShot(cam, "render_18_restroom_granite_urinals.png", new Vector3(-3.40f, 3.70f + 1.35f, 42.80f), new Vector3(-1.95f, 3.70f + 0.95f, 47.00f), 1280, 800);

            // 18b. Restroom cubicles partition bank, aluminum posts, doors, elevated legs (corresponds to real photo 23)
            RenderShot(cam, "render_18b_restroom_cubicles_partitions.png", new Vector3(-4.80f, 3.70f + 1.45f, 42.20f), new Vector3(-7.90f, 3.70f + 1.30f, 47.00f), 1280, 800);

            // 18c. Restroom cubicle interior: white porcelain toilet, flush plate, paper dispenser (corresponds to real photo 26)
            RenderShot(cam, "render_18c_restroom_cubicle_toilet_interior.png", new Vector3(-6.55f, 3.70f + 1.40f, 43.95f), new Vector3(-8.90f, 3.70f + 0.36f, 44.025f), 1280, 800);

            // 18d. Women's Restroom right wing overview: 5 cubicles, vanity counter, zero urinals
            RenderShot(cam, "render_18d_womens_restroom_overview.png", new Vector3(3.20f, 3.70f + 1.45f, 43.20f), new Vector3(1.90f, 3.70f + 1.05f, 47.80f), 1280, 800);

            // --- DETAILED VEGETATION & BOTANICAL SHOTS ---
            // 23. Royal Palm tree, crownshaft & fronds close-up (Photo 34, 66)
            RenderShot(cam, "render_23_vegetation_royal_palms_closeup.png", new Vector3(-15.5f, 2.2f, 8.0f), new Vector3(-18.5f, 7.5f, 10.0f), 1280, 800);

            // 24. Raised planter detail: Dark compost soil bed, Sansevieria sword plants, ferns, trunk base
            RenderShot(cam, "render_24_vegetation_planter_soil_ferns.png", new Vector3(-16.8f, 1.1f, 8.8f), new Vector3(-18.5f, 0.25f, 10.0f), 1280, 800);

            // 25. Walkway garden hedges and border shrubs (Photos 53, 54)
            RenderShot(cam, "render_25_vegetation_walkway_hedges_canopy.png", new Vector3(18.5f, 1.2f, 22.0f), new Vector3(18.2f, 0.8f, 8.0f), 1280, 800);

            // 26. Campus shade tree buttress, organic canopy and lawn tufts (Photos 66, 67)
            RenderShot(cam, "render_26_vegetation_shade_trees_lawn.png", new Vector3(-12.0f, 1.8f, -6.0f), new Vector3(-20.0f, 3.8f, 3.0f), 1280, 800);

            // 27. West garden lawn: Mature shade trees, grass field with tufts & wildflowers, low seat walls (Photos 66, 67, 71)
            RenderShot(cam, "render_27_vegetation_west_garden_lawn.png", new Vector3(-22.0f, 1.8f, 20.0f), new Vector3(-36.0f, 3.2f, 30.0f), 1280, 800);

            // 28. Rear building corridor lawn strip: Raised grass strip, storm drains, and foundation hedge (Photo 68)
            RenderShot(cam, "render_28_vegetation_rear_corridor_lawn.png", new Vector3(-10.25f, 1.6f, 10.0f), new Vector3(-10.25f, 0.4f, 28.0f), 1280, 800);

            Object.DestroyImmediate(camObj);
            if (playerObj != null) playerObj.SetActive(true);
            if (playerCam != null) playerCam.SetActive(true);
            Debug.Log($"[FICCT] Captured reference screenshots to {OutputDir}");
        }

        private static void RenderShot(Camera cam, string fileName, Vector3 pos, Vector3 lookAt, int width, int height)
        {
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);

            File.WriteAllBytes(Path.Combine(OutputDir, fileName), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
