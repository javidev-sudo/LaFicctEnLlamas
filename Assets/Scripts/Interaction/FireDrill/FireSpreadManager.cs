using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Spreads the fire through floors 4 and 3. When the drill's fire starts it ignites the seed fires
    /// (auditorium first) and then, every <see cref="spreadInterval"/> seconds, each burning fire lights the
    /// nearest free spot of its floor (no walls in between), up to <see cref="maxFires"/>.
    /// When a big fire reaches a facade window, flames and black smoke come out of it and the glass breaks.
    /// </summary>
    public sealed class FireSpreadManager : MonoBehaviour
    {
        [Serializable]
        public sealed class WindowSpot
        {
            public Vector3 outside;    // flame position, just outside the glass
            public Vector3 inside;     // point in the room behind the window
            public Vector3 normal;     // facade outward direction
            public Renderer glass;
            public float width = 2.6f;
            [NonSerialized] public bool burning;
        }

        public static FireSpreadManager Instance { get; private set; }

        [Header("Assets (set by the installer)")]
        [SerializeField] private GameObject firePrefab;
        [SerializeField] private Material smokeMaterial;
        [SerializeField] private Material scorchMaterial;

        [Header("Spread")]
        [SerializeField] private List<DrillFirePoint> seeds = new List<DrillFirePoint>();
        [SerializeField] private List<Vector3> candidates = new List<Vector3>();
        [SerializeField] private List<WindowSpot> windows = new List<WindowSpot>();
        [SerializeField] private Vector2 spreadInterval = new Vector2(32f, 40f);
        [SerializeField] private float spreadDistance = 4.5f;
        [SerializeField] private int maxFires = 34;
        [SerializeField] private int maxFiresPerFloor = 18;
        [SerializeField] private float growSeconds = 90f;
        [SerializeField] private float windowMinAge = 20f;

        [Header("Auditorium (smoke is slower with its doors closed)")]
        [SerializeField] private Vector3 auditoriumCenter;
        [SerializeField] private Vector3 auditoriumSize;
        [SerializeField] private DoorsClosedMission auditoriumDoors;

        private readonly List<DrillFirePoint> _fires = new List<DrillFirePoint>();
        private readonly Dictionary<DrillFirePoint, float> _nextSpread = new Dictionary<DrillFirePoint, float>();
        private readonly HashSet<int> _usedCandidates = new HashSet<int>();
        private float _tick;
        private int _created;

        public Material SmokeMaterial => smokeMaterial;
        public Material ScorchMaterial => scorchMaterial;
        public float GrowSeconds => growSeconds;
        public IReadOnlyList<DrillFirePoint> Fires => _fires;
        public int BurningCount => _fires.Count(f => f != null && f.IsBurning);
        public int WindowsBurning => windows.Count(w => w.burning);
        public bool AuditoriumDoorsClosed => auditoriumDoors != null && auditoriumDoors.AllClosed;

        public void Configure(GameObject prefab, Material smoke, Material scorch, List<DrillFirePoint> seedFires,
            List<Vector3> spreadSpots, List<WindowSpot> windowSpots, Bounds auditorium, DoorsClosedMission doors)
        {
            firePrefab = prefab;
            smokeMaterial = smoke;
            scorchMaterial = scorch;
            seeds = seedFires;
            candidates = spreadSpots;
            windows = windowSpots;
            auditoriumCenter = auditorium.center;
            auditoriumSize = auditorium.size;
            auditoriumDoors = doors;
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable() => DrillManager.FireStarted += Begin;
        private void OnDisable() => DrillManager.FireStarted -= Begin;

        public bool IsInAuditorium(Vector3 p)
        {
            Vector3 d = p - auditoriumCenter;
            return Mathf.Abs(d.x) <= auditoriumSize.x * 0.5f && Mathf.Abs(d.y) <= auditoriumSize.y * 0.5f
                   && Mathf.Abs(d.z) <= auditoriumSize.z * 0.5f;
        }

        /// <summary>Called by each fire when it ignites.</summary>
        public void Register(DrillFirePoint fire)
        {
            if (_fires.Contains(fire)) return;
            _fires.Add(fire);
            _nextSpread[fire] = Time.time + UnityEngine.Random.Range(spreadInterval.x, spreadInterval.y);
            // Seeds and spread fires occupy their spot
            for (int i = 0; i < candidates.Count; i++)
                if ((candidates[i] - fire.transform.position).sqrMagnitude < 1.6f * 1.6f) _usedCandidates.Add(i);
        }

        private readonly List<Renderer> _curtains = new List<Renderer>();
        private static readonly System.Text.RegularExpressions.Regex CurtainName =
            new System.Text.RegularExpressions.Regex("(?i)cortin|curtain");

        /// <summary>Curtains that are burning or burnt (for tests).</summary>
        public int CurtainsBurning { get; private set; }

        private void Begin()
        {
            // Curtains in the scene (any object named "Cortina"/"Curtain"), found at runtime
            _curtains.Clear();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                if (!(r is ParticleSystemRenderer) && CurtainName.IsMatch(r.name)) _curtains.Add(r);

            foreach (var s in seeds)
                if (s != null) StartCoroutine(IgniteLater(s));
        }

        private static IEnumerator IgniteLater(DrillFirePoint fp)
        {
            if (fp.Delay > 0f) yield return new WaitForSeconds(fp.Delay);
            fp.Ignite();
        }

        private void Update()
        {
            var dm = DrillManager.Instance;
            if (dm == null || dm.Phase == DrillManager.DrillPhase.Normal) return;
            _tick -= Time.deltaTime;
            if (_tick > 0f) return;
            _tick = 0.5f;

            // Spread
            foreach (var fire in _fires.ToArray())
            {
                if (fire == null || !fire.IsBurning) continue;
                if (Time.time < _nextSpread[fire]) continue;
                _nextSpread[fire] = Time.time + UnityEngine.Random.Range(spreadInterval.x, spreadInterval.y);
                if (BurningCount >= maxFires) break;
                TrySpreadFrom(fire);
            }

            // Windows
            foreach (var w in windows)
            {
                if (w.burning) continue;
                bool reached = _fires.Any(f => f != null && f.IsBurning && f.IsLarge && f.Age >= windowMinAge
                                               && Mathf.Abs(f.transform.position.y - w.inside.y) < 1.5f
                                               && Vector3.Distance(Flat(f.transform.position), Flat(w.inside)) < spreadDistance);
                if (reached) IgniteWindow(w);
            }
        }

        private void TrySpreadFrom(DrillFirePoint fire)
        {
            Vector3 from = fire.transform.position;
            int floor = fire.Floor;
            if (_fires.Count(f => f != null && f.IsBurning && f.Floor == floor) >= maxFiresPerFloor) return;
            var options = new List<int>();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (_usedCandidates.Contains(i)) continue;
                Vector3 c = candidates[i];
                if (Mathf.Abs(c.y - from.y) > 1.2f) continue; // same floor only
                if (Vector3.Distance(Flat(c), Flat(from)) > spreadDistance) continue;
                // Fire does not jump through walls or closed doors
                if (Physics.Linecast(from + Vector3.up * 1.0f, c + Vector3.up * 1.0f, out var hit, ~(1 << 2), QueryTriggerInteraction.Ignore)
                    && hit.collider.GetComponentInParent<NpcPerson>() == null) continue;
                options.Add(i);
            }
            if (options.Count == 0) return;
            options = options.OrderBy(i => Vector3.Distance(candidates[i], from)).Take(3).ToList();
            int pick = options[UnityEngine.Random.Range(0, options.Count)];
            _usedCandidates.Add(pick);
            CreateFire(candidates[pick], fire.Zone);
        }

        /// <summary>Starts a fire at any point (e.g. the stair collapse). Large fires can't be extinguished.</summary>
        public DrillFirePoint IgniteAt(Vector3 pos, string zone, bool large) => CreateFire(pos, zone, large);

        private DrillFirePoint CreateFire(Vector3 pos, string zone, bool large = false)
        {
            var go = new GameObject($"FuegoPropagado_{++_created}");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;

            GameObject visual = null;
            if (firePrefab != null)
            {
                visual = Instantiate(firePrefab, go.transform);
                visual.name = "FireFX";
                visual.transform.localPosition = Vector3.zero;
            }

            var lightGo = new GameObject("FireLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.48f, 0.12f);
            light.shadows = LightShadows.None;

            var fp = go.AddComponent<DrillFirePoint>();
            fp.Configure(zone, 0f, large, visual, light);
            if (visual != null) visual.SetActive(false);
            light.enabled = false;
            fp.Ignite();
            return fp;
        }

        private void IgniteWindow(WindowSpot w)
        {
            w.burning = true;
            var go = new GameObject("FuegoVentana");
            go.transform.SetParent(transform, false);
            go.transform.position = w.outside;
            go.transform.rotation = Quaternion.LookRotation(w.normal);

            // Flames along the window opening, leaning out of the facade
            int flames = w.width > 4f ? 3 : 2;
            for (int i = 0; i < flames; i++)
            {
                if (firePrefab == null) break;
                float t = flames == 1 ? 0f : (i / (float)(flames - 1) - 0.5f);
                var f = Instantiate(firePrefab, go.transform);
                f.name = "LlamasVentana";
                f.transform.localPosition = new Vector3(t * (w.width - 0.8f), 0f, 0.1f);
                f.transform.localScale = Vector3.one * 1.3f;
                foreach (var ps in f.GetComponentsInChildren<ParticleSystem>(true)) ps.Play(true);
            }

            var light = new GameObject("LuzVentana").AddComponent<Light>();
            light.transform.SetParent(go.transform, false);
            light.transform.localPosition = new Vector3(0f, 0.8f, 0.6f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.45f, 0.1f);
            light.range = 9f;
            light.intensity = 4f;
            light.shadows = LightShadows.None;

            if (smokeMaterial != null)
                DrillFirePoint.CreateSmoke(go.transform, smokeMaterial, new Color(0.08f, 0.08f, 0.08f, 0.75f), true);

            if (w.glass != null) w.glass.enabled = false; // the glass bursts
            BurnCurtainsAt(w);
        }

        private void BurnCurtainsAt(WindowSpot w)
        {
            Bounds win = w.glass != null ? w.glass.bounds : new Bounds(w.outside + Vector3.up, new Vector3(w.width, 2.6f, w.width));
            win.Expand(new Vector3(0.6f, 0.4f, 0.6f) + new Vector3(Mathf.Abs(w.normal.x), 0f, Mathf.Abs(w.normal.z)) * 0.8f);
            foreach (var c in _curtains)
            {
                if (c == null || !c.enabled || c.GetComponent<CurtainBurn>() != null) continue;
                if (!c.bounds.Intersects(win)) continue;
                c.gameObject.AddComponent<CurtainBurn>().Begin(firePrefab, -w.normal);
                CurtainsBurning++;
            }
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // ── Queries used by the player's health ──

        /// <summary>Smoke density (0..1) at a point: 1 deep inside a smoke cloud, 0 outside.</summary>
        public float SmokeDensityAt(Vector3 p)
        {
            float best = 0f;
            foreach (var f in _fires)
            {
                if (f == null || f.SmokeRadius <= 0f) continue;
                if (Mathf.Abs(p.y - f.transform.position.y) > 2.6f) continue; // smoke stays on its floor
                float r = f.SmokeRadius;
                float d = Vector3.Distance(Flat(p), Flat(f.transform.position));
                float density = Mathf.Clamp01((r - d) / Mathf.Max(0.5f, r * 0.35f));
                if (density > best) best = density;
            }
            return best;
        }

        /// <summary>True when the point is inside the flames of a burning fire.</summary>
        public bool IsInFlames(Vector3 p)
        {
            foreach (var f in _fires)
            {
                if (f == null || !f.IsBurning) continue;
                if (p.y < f.transform.position.y - 0.5f || p.y > f.transform.position.y + 2.2f) continue;
                if (Vector3.Distance(Flat(p), Flat(f.transform.position)) < f.DamageRadius) return true;
            }
            return false;
        }
    }
}
