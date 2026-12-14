using FicctModulo236.Interaction;
using UnityEngine;
using UnityEngine.AI;

namespace FicctModulo236.Editor
{
    /// <summary>
    /// Phase 5: blocked route. Rubble for the main stair flight that goes from the 3rd floor down to the half
    /// landing (world x 3..6.8, z 28.8..31.4). It stays hidden until RouteBlocker collapses it 75 s after the
    /// alarm; then its NavMeshObstacle (carve) removes that flight from the NavMesh and its collider blocks the
    /// player. Installed after the NavMesh bake, and inactive, so it is not baked in.
    /// </summary>
    internal static class FireDrillPhase5
    {
        private const float F3 = 11.1f, Mid = 9.3f, X0 = 2.8f, X1 = 6.3f;
        private static float SlopeY(float x) => Mathf.Lerp(F3, Mid, Mathf.InverseLerp(X0, X1, x));

        public static string Install(Transform root)
        {
            var rb = new GameObject("RutaBloqueada_EscaleraPrincipal");
            rb.transform.SetParent(root, false);
            var blocker = rb.AddComponent<RouteBlocker>();

            var debris = new GameObject("Escombros_Tramo_P3");
            debris.transform.SetParent(rb.transform, false);

            // Blocks the player (invisible, covers the whole flight up to below the flight above)
            var col = debris.AddComponent<BoxCollider>();
            col.center = new Vector3(4.9f, 10.9f, 30.1f);
            col.size = new Vector3(3.8f, 3.8f, 2.6f);

            // Removes the flight from the NavMesh at runtime
            var obstacle = debris.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(5.0f, 10.3f, 30.1f);
            obstacle.size = new Vector3(4.2f, 2.6f, 2.7f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;

            var concrete = FireDrillPhase2.SaveMat("Debris", new Color(0.36f, 0.34f, 0.31f), Color.black);
            var burnt = FireDrillPhase2.SaveMat("DebrisBurnt", new Color(0.09f, 0.08f, 0.07f), Color.black);
            var steel = FireDrillPhase2.SaveMat("DebrisSteel", new Color(0.25f, 0.24f, 0.24f), Color.black);

            // Collapsed ceiling slab lying across the flight
            Piece(debris.transform, "LosaCaida", new Vector3(4.6f, SlopeY(4.6f) + 0.35f, 30.1f), new Vector3(3.3f, 0.28f, 2.3f), new Vector3(6f, 12f, -22f), concrete);
            Piece(debris.transform, "LosaCaida_2", new Vector3(5.6f, SlopeY(5.6f) + 0.7f, 29.6f), new Vector3(1.8f, 0.22f, 1.4f), new Vector3(-18f, 40f, 30f), burnt);
            // Fallen beam
            Piece(debris.transform, "VigaCaida", new Vector3(4.2f, SlopeY(4.2f) + 1.0f, 30.0f), new Vector3(0.32f, 0.32f, 3.4f), new Vector3(0f, 25f, 38f), steel);
            Piece(debris.transform, "VigaCaida_2", new Vector3(5.3f, SlopeY(5.3f) + 0.9f, 30.6f), new Vector3(3.0f, 0.2f, 0.2f), new Vector3(0f, -30f, 25f), steel);
            // Rubble blocks
            var rng = new System.Random(5);
            for (int i = 0; i < 14; i++)
            {
                float x = Mathf.Lerp(3.1f, 6.4f, (float)rng.NextDouble());
                float z = Mathf.Lerp(28.95f, 31.25f, (float)rng.NextDouble());
                float s = Mathf.Lerp(0.3f, 0.85f, (float)rng.NextDouble());
                Piece(debris.transform, $"Escombro_{i + 1}", new Vector3(x, SlopeY(x) + s * 0.45f, z),
                    new Vector3(s, s * Mathf.Lerp(0.5f, 0.9f, (float)rng.NextDouble()), s * Mathf.Lerp(0.7f, 1.2f, (float)rng.NextDouble())),
                    new Vector3(rng.Next(-30, 30), rng.Next(0, 360), rng.Next(-30, 30)), i % 3 == 0 ? burnt : concrete);
            }
            debris.SetActive(false);

            Vector3 landing = FireDrillPhase2.OnNav(new Vector3(1.6f, F3 + 0.3f, 31.6f)) + Vector3.up * 0.1f;
            blocker.Configure(debris, new Vector3(4.8f, SlopeY(4.8f), 30.1f), landing, 75f);
            return "Ruta bloqueada: escalera principal 3er→2do piso a los 75 s de la alarma.";
        }

        private static void Piece(Transform parent, string name, Vector3 pos, Vector3 size, Vector3 euler, Material mat)
        {
            var g = FireDrillPhase2.Box(parent, name, Vector3.zero, size, mat);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(euler);
        }
    }
}
