using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Added at runtime by the FireSpreadManager to a curtain whose window caught fire: the cloth gets scorched,
    /// then burns from the bottom up with small flames along its lower edge, and finally disappears.
    /// The scene object itself is not modified (only during Play).
    /// </summary>
    public sealed class CurtainBurn : MonoBehaviour
    {
        private const float ScorchSeconds = 6f;
        private const float BurnSeconds = 10f;
        private static readonly Color Charred = new Color(0.05f, 0.04f, 0.03f);

        public bool Done { get; private set; }

        public void Begin(GameObject firePrefab, Vector3 insideDir)
        {
            StartCoroutine(Burn(firePrefab, insideDir));
        }

        private IEnumerator Burn(GameObject firePrefab, Vector3 insideDir)
        {
            var rend = GetComponent<Renderer>();
            if (rend == null) { Done = true; yield break; }
            var mats = rend.materials; // instances: the shared curtain material stays untouched
            var start = new Color[mats.Length];
            for (int i = 0; i < mats.Length; i++)
                start[i] = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : mats[i].color;

            // Flames along the lower edge, on the room side
            var b = rend.bounds;
            bool alongX = b.size.x >= b.size.z;
            float length = alongX ? b.size.x : b.size.z;
            int count = Mathf.Clamp(Mathf.RoundToInt(length / 2.2f), 1, 9);
            var flames = new List<Transform>();
            var root = new GameObject("LlamasCortina").transform;
            root.SetParent(transform.parent, true);
            for (int i = 0; i < count && firePrefab != null; i++)
            {
                float t = (i + 0.5f) / count - 0.5f;
                Vector3 p = b.center + (alongX ? Vector3.right : Vector3.forward) * (t * (length - 0.6f));
                p.y = b.min.y + 0.2f;
                p += insideDir.normalized * 0.15f;
                var f = Instantiate(firePrefab, p, Quaternion.identity, root);
                f.name = "LlamaCortina";
                f.transform.localScale = Vector3.one * 0.6f;
                foreach (var ps in f.GetComponentsInChildren<ParticleSystem>(true)) ps.Play(true);
                flames.Add(f.transform);
            }

            // 1) Scorch
            for (float e = 0f; e < ScorchSeconds; e += Time.deltaTime)
            {
                float k = e / ScorchSeconds;
                for (int i = 0; i < mats.Length; i++) SetColor(mats[i], Color.Lerp(start[i], Charred, k));
                yield return null;
            }

            // 2) Burn from the bottom up (the top edge stays where it hangs)
            Vector3 scale0 = transform.localScale;
            float top = rend.bounds.max.y;
            for (float e = 0f; e < BurnSeconds; e += Time.deltaTime)
            {
                float k = Mathf.Lerp(1f, 0.05f, e / BurnSeconds);
                transform.localScale = new Vector3(scale0.x, scale0.y * k, scale0.z);
                float dy = top - rend.bounds.max.y;
                transform.position += Vector3.up * dy;
                float bottom = rend.bounds.min.y + 0.2f;
                foreach (var f in flames) f.position = new Vector3(f.position.x, bottom, f.position.z);
                yield return null;
            }

            rend.enabled = false;
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Done = true;
            Destroy(root.gameObject, 4f);
        }

        private static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }
    }
}
