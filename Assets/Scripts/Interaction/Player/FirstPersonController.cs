using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Playable character facade and coordinator.
    /// Orchestrates decoupled locomotion physics (PlayerLocomotion), camera view (PlayerViewController),
    /// interaction detection (PlayerInteraction), UI presentation (PlayerHUD), and abstract input (IPlayerInputProvider).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerLocomotion))]
    [RequireComponent(typeof(PlayerViewController))]
    [RequireComponent(typeof(PlayerInteraction))]
    [RequireComponent(typeof(PlayerHUD))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("Character Rig References")]
        [SerializeField] private GameObject characterBody;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;

        public static readonly Vector3 ParkingSpawnPosition = new Vector3(-19.5f, 0.2f, 15.0f);
        public static readonly Quaternion ParkingSpawnRotation = Quaternion.Euler(0f, 90f, 0f);

        private CharacterController _controller;
        private PlayerLocomotion _locomotion;
        private PlayerViewController _view;
        private PlayerInteraction _interaction;
        private PlayerHUD _hud;
        private PlayerInventory _inventory;
        private IPlayerInputProvider _inputProvider;
        private Camera _cam;
        private Light _flashlight;

        public Camera PlayerCamera => _view != null ? _view.PlayerCamera : (_cam != null ? _cam : (_cam = GetComponentInChildren<Camera>(true)));
        public bool IsThirdPerson => _view != null && _view.IsThirdPerson;
        public string ActivePrompt => _interaction != null ? _interaction.ActivePrompt : "";
        public PlayerLocomotion Locomotion => _locomotion;
        public PlayerViewController ViewController => _view;
        public PlayerHUD HUD => _hud;
        public PlayerInventory Inventory => _inventory;

        public bool IsFlashlightOn => _flashlight != null && _flashlight.enabled;

        public void ToggleFlashlight()
        {
            if (_flashlight != null)
                _flashlight.enabled = !_flashlight.enabled;
        }

        public void SetFlashlight(bool on)
        {
            if (_flashlight != null)
                _flashlight.enabled = on;
        }

        public void SetInputProvider(IPlayerInputProvider provider) => _inputProvider = provider;


        public void BindCharacterRig(GameObject body, Transform lArm, Transform rArm, Transform lLeg, Transform rLeg)
        {
            characterBody = body;
            leftArm = lArm;
            rightArm = rArm;
            leftLeg = lLeg;
            rightLeg = rLeg;

            if (_locomotion != null)
                _locomotion.BindCharacterRig(body, lArm, rArm, lLeg, rLeg);
            if (_view != null)
                _view.Initialize(PlayerCamera, body);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _locomotion = GetComponent<PlayerLocomotion>();
            _view = GetComponent<PlayerViewController>();
            _interaction = GetComponent<PlayerInteraction>();
            _hud = GetComponent<PlayerHUD>();
            _inventory = GetComponent<PlayerInventory>() ?? gameObject.AddComponent<PlayerInventory>();
            if (_inputProvider == null)
                _inputProvider = GetComponent<IPlayerInputProvider>() ?? gameObject.AddComponent<UnifiedInputProvider>();

            _cam = GetComponentInChildren<Camera>();
            if (_cam != null)
            {
                _flashlight = _cam.GetComponentInChildren<Light>();
                if (_flashlight != null) _flashlight.enabled = false;
            }

            _locomotion.Initialize(_controller, characterBody, leftArm, rightArm, leftLeg, rightLeg);
            _view.Initialize(_cam, characterBody);

            if (characterBody != null)
            {
                characterBody.SetActive(IsThirdPerson);
                characterBody.transform.localPosition = Vector3.zero;
                characterBody.transform.localRotation = Quaternion.identity;
                var anim = characterBody.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    anim.enabled = true;
                    if (anim.isHuman) anim.Rebind();
                }
            }

            // Always start at the parking lot side when entering gameplay
            RespawnAtParking();

            var campus = GameObject.Find("Campus_Content") ?? GameObject.Find("Modulo236_FICCT_World");
            if (campus != null)
            {
                SceneGameplayBinder.EnsureBuildingVisibility(campus);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && _view != null && _view.CursorLocked)
                _view.SetCursorLock(true);
        }

        private void Update()
        {
            PlayerInputState input = _inputProvider != null ? _inputProvider.GetPlayerInput() : default;

            // 1. Settings Menu Toggle (ESC)
            if (input.ToggleCursorLock)
            {
                if (_hud != null && _hud.IsInventoryOpen)
                {
                    _hud.CloseInventory();
                }
                else if (_hud != null)
                {
                    _hud.ToggleSettingsMenu();
                }
                else if (_view != null)
                {
                    _view.ToggleCursorLock();
                }
            }

            // Suppress gameplay inputs when Settings / Pause Menu or Inventory is active
            if (_hud != null && (_hud.IsSettingsOpen || _hud.IsInventoryOpen))
            {
                return;
            }

            if (_view != null && !_view.CursorLocked && input.CaptureCursor)
            {
                _view.SetCursorLock(true);
            }

            if (_view != null)
            {
                _view.ProcessLook(input.Look);
            }

            // 2. Locomotion
            if (_locomotion != null)
            {
                Camera activeCam = _view != null ? _view.PlayerCamera : _cam;
                bool is3rd = _view != null && _view.IsThirdPerson;
                _locomotion.ProcessMovement(input.Move, input.Sprint, input.Crouch, input.Jump, activeCam, is3rd);
            }

            // 3. Camera Positioning & Head Bob
            if (_view != null && _locomotion != null)
            {
                _view.UpdateCamera(_locomotion.EyeHeight, _locomotion.WalkCycle, _locomotion.IsGrounded);
            }

            // 4. Interaction (F for item pickups, E for doors/elevators/targets)
            bool isPickupTarget = _interaction != null && _interaction.CurrentTarget is WorldItemPickup;
            if (_interaction != null && _view != null)
            {
                bool interactTrigger = isPickupTarget
                    ? (input.UseSelectedItem || (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.fKey.wasPressedThisFrame))
                    : input.Interact;
                _interaction.UpdateInteraction(_view.PlayerCamera, _view.IsThirdPerson, _view.ThirdPersonDistance, interactTrigger);
            }

            // 5. Shortcuts & Inventory Quick Use (F) / Drop (Q)
            if (!isPickupTarget && input.UseSelectedItem)
            {
                UseSelectedItem();
            }
            else if (!isPickupTarget && input.ToggleFlashlight && !input.UseSelectedItem)
            {
                ToggleFlashlight();
            }

            if (input.DropSelectedItem && _inventory != null)
            {
                DropSelectedItemAtAim();
            }

            if (input.CycleInventoryDelta != 0 && _inventory != null)
            {
                _inventory.CycleSelection(input.CycleInventoryDelta);
            }

            HandleShortcuts(input);
        }

        private void DropSelectedItemAtAim()
        {
            if (_inventory == null) return;
            Camera cam = _view != null ? _view.PlayerCamera : _cam;
            Vector3 dropPos = transform.position + transform.forward * 1.6f;

            if (cam != null)
            {
                Ray ray = new Ray(cam.transform.position, cam.transform.forward);
                if (TryRaycastNonPlayer(ray, 6.0f, out RaycastHit hit))
                {
                    if (hit.normal.y > 0.55f)
                    {
                        dropPos = hit.point;
                    }
                    else
                    {
                        Vector3 backOff = hit.point - ray.direction * 0.45f;
                        if (TryRaycastNonPlayer(new Ray(backOff + Vector3.up * 0.5f, Vector3.down), 6.0f, out RaycastHit floorHit))
                            dropPos = floorHit.point;
                        else
                            dropPos = hit.point;
                    }
                }
                else
                {
                    Vector3 ahead = transform.position + transform.forward * 1.8f + Vector3.up * 1.5f;
                    if (TryRaycastNonPlayer(new Ray(ahead, Vector3.down), 6.0f, out RaycastHit floorHit))
                        dropPos = floorHit.point;
                }
            }

            _inventory.DropSelectedItem(dropPos);
        }

        private bool TryRaycastNonPlayer(Ray ray, float maxDist, out RaycastHit bestHit)
        {
            bestHit = default;
            RaycastHit[] hits = Physics.RaycastAll(ray, maxDist, ~0, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            bool found = false;
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.transform.IsChildOf(transform)) continue;
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    bestHit = h;
                    found = true;
                }
            }
            return found;
        }

        public void UseSelectedItem()
        {
            var selected = _inventory != null ? _inventory.SelectedItem : null;
            if (_interaction != null && _interaction.CurrentTarget is IItemUseTarget useTarget)
            {
                bool ok = useTarget.TryUseItem(gameObject, selected, out string feedback);
                _inventory?.Notify(feedback, !ok);
                return;
            }

            if (selected != null)
            {
                if (selected.ItemId == "linterna")
                {
                    ToggleFlashlight();
                    _inventory.Notify(IsFlashlightOn ? "Linterna encendida" : "Linterna apagada", false);
                }
                else if (selected.ItemId == "celular")
                {
                    _inventory.Notify($"Teléfono: {System.DateTime.Now:HH:mm} · Explorando Módulo 236", false);
                }
                else if (selected.ItemId == "extintor")
                {
                    // In the fire drill, FireExtinguisherTool sprays while F is held
                    if (GetComponent<FireExtinguisherTool>() == null)
                        _inventory.Notify("Extintor activado (acción de prueba sin afectar al mapa)", false);
                }
                else if (selected.ItemId == "llaves_vehiculo")
                {
                    _inventory.Notify("Llaves de vehículo listas (integración futura)", false);
                }
                else
                {
                    _inventory.Notify($"Acércate a un objetivo compatible para usar {selected.DisplayName}.", true);
                }
                return;
            }

            ToggleFlashlight();
        }

        private void HandleShortcuts(PlayerInputState input)
        {
            if (input.TogglePerspective && _view != null)
            {
                _view.TogglePerspective();
            }

            if (input.ToggleHelp && _hud != null)
                _hud.ToggleHelp();

            if (input.Respawn)
                RespawnAtParking();

            // Floor debug teleportation shortcuts
            if (input.HasTeleportRequest)
            {
                if (input.TeleportFloor >= 0 && input.TeleportFloor <= 4)
                    TeleportTo(new Vector3(0f, BuildingSpec.FloorY(input.TeleportFloor) + 0.15f, 7.2f));
                else if (input.TeleportFloor == 5)
                    TeleportTo(new Vector3(0f, 0.2f, -9.5f));
            }
        }

        public void RespawnAtParking()
        {
            TeleportTo(ParkingSpawnPosition);
            transform.rotation = ParkingSpawnRotation;
            if (_view != null)
            {
                _view.Yaw = ParkingSpawnRotation.eulerAngles.y;
                _view.Pitch = 0f;
            }
        }

        public void TeleportTo(Vector3 pos)
        {
            if (_locomotion != null)
                _locomotion.Teleport(pos);
            else if (_controller != null)
            {
                _controller.enabled = false;
                transform.position = pos;
                _controller.enabled = true;
            }
        }
    }
}
