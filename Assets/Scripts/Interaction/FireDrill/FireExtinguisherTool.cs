using UnityEngine;
using UnityEngine.InputSystem;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Fire extinguisher (added to the player at runtime by the DrillManager).
    /// With the "extintor" item selected, hold F: a white powder jet (particles) comes out of the camera and a
    /// raycast (5 m) finds the fire being aimed at. Small fires go out after ~2.5 s; large fires cannot be
    /// put out ("evacúa"). 15 s of charge per extinguisher; when empty the item is used up.
    /// </summary>
    public sealed class FireExtinguisherTool : MonoBehaviour
    {
        public const string ItemId = "extintor";
        public const float MaxCharge = 15f;
        private const float Range = 5f;

        private FirstPersonController _controller;
        private PlayerInventory _inventory;
        private ParticleSystem _spray;
        private float _charge = MaxCharge;
        private bool _hadItem;
        private float _nextMessage;

        public float Charge01 => _charge / MaxCharge;
        public bool HasExtinguisher => _inventory != null && _inventory.HasItem(ItemId);
        public bool IsSelected => _inventory != null && _inventory.SelectedItem != null && _inventory.SelectedItem.ItemId == ItemId;
        public bool IsSpraying { get; private set; }
        /// <summary>Lets tests spray without a keyboard.</summary>
        public bool ForceSpray { get; set; }
        public DrillFirePoint LastTarget { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<FirstPersonController>();
            _inventory = GetComponent<PlayerInventory>();
            if (_inventory != null) _inventory.OnInventoryChanged += OnInventoryChanged;
            _hadItem = HasExtinguisher;
        }

        private void OnDestroy()
        {
            if (_inventory != null) _inventory.OnInventoryChanged -= OnInventoryChanged;
        }

        private void OnInventoryChanged()
        {
            bool has = HasExtinguisher;
            bool picked = has && !_hadItem;
            _hadItem = has;
            if (picked)
            {
                _charge = MaxCharge; // a new (full) extinguisher was picked up
                _inventory.SelectItemById(ItemId); // ready to use right away
                DrillManager.Notify("Extintor listo: mantén [F] o clic izquierdo apuntando a la base del fuego.");
            }
        }

        private void Update()
        {
            bool held = ForceSpray || (Keyboard.current != null && Keyboard.current.fKey.isPressed)
                        || (Mouse.current != null && Mouse.current.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked);
            if (held && !IsSelected && HasExtinguisher)
                Message("Selecciona el extintor con la rueda del mouse para usarlo.", true);
            bool canSpray = held && IsSelected && _charge > 0f && _controller != null && _controller.enabled
                            && _controller.HUD != null && !_controller.HUD.IsInventoryOpen && !_controller.HUD.IsSettingsOpen;
            SetSpray(canSpray);
            if (!canSpray) return;

            _charge = Mathf.Max(0f, _charge - Time.deltaTime);
            SprayAtFire();

            if (_charge <= 0f)
            {
                SetSpray(false);
                _inventory.ConsumeItem(ItemId);
                DrillManager.Notify("Extintor vacío. Busca otro o evacúa.", true);
            }
        }

        private void SprayAtFire()
        {
            var cam = _controller.PlayerCamera;
            if (cam == null) return;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            LastTarget = null;

            // Raycast including the fires' trigger hitboxes; stop at the first solid surface
            var hits = Physics.RaycastAll(ray, Range, Physics.DefaultRaycastLayers | (1 << 2), QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                var fire = h.collider.GetComponentInParent<DrillFirePoint>();
                if (fire != null && fire.IsBurning)
                {
                    LastTarget = fire;
                    var result = fire.ApplyExtinguisher(Time.deltaTime);
                    if (result == DrillFirePoint.ExtinguishResult.TooLarge) Message("Fuego demasiado grande: ¡evacúa!", true);
                    else if (result == DrillFirePoint.ExtinguishResult.Extinguished) Message("¡Fuego apagado!", false, true);
                    return;
                }
                if (!h.collider.isTrigger) return; // wall, furniture...
            }
        }

        private void Message(string text, bool warning, bool force = false)
        {
            if (!force && Time.time < _nextMessage) return;
            _nextMessage = Time.time + 2f;
            DrillManager.Notify(text, warning);
        }

        private void SetSpray(bool on)
        {
            IsSpraying = on;
            if (on && _spray == null) _spray = CreateSpray();
            if (_spray == null) return;
            if (on && !_spray.isEmitting) _spray.Play();
            else if (!on && _spray.isEmitting) _spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private ParticleSystem CreateSpray()
        {
            var cam = _controller.PlayerCamera;
            if (cam == null) return null;
            var go = new GameObject("ChorroExtintor");
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0.18f, -0.22f, 0.45f);
            go.transform.localRotation = Quaternion.identity;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(7f, 10f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startColor = new Color(0.95f, 0.95f, 0.95f, 0.7f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.25f;
            main.maxParticles = 400;

            var em = ps.emission;
            em.rateOverTime = 160f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7f;
            shape.radius = 0.03f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 4f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = go.GetComponent<ParticleSystemRenderer>();
            var fires = FireSpreadManager.Instance;
            if (fires != null && fires.SmokeMaterial != null) r.sharedMaterial = fires.SmokeMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }
    }
}
