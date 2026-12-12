using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Scans for interactables via raycast and proximity, presents interaction prompts,
    /// and dispatches interaction events when the interaction key is pressed.
    /// Completely separated from locomotion physics and input handling.
    /// </summary>
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private float interactDistance = 2.8f;
        [SerializeField] private float proximityRadius = 2.6f;

        private IInteractable _currentTarget;
        private string _activePrompt = "";

        public string ActivePrompt => _activePrompt;
        public IInteractable CurrentTarget => _currentTarget;

        public void ClearPrompt()
        {
            _currentTarget = null;
            _activePrompt = "";
        }

        public void UpdateInteraction(Camera playerCamera, bool isThirdPerson, float thirdPersonDistance, bool interactTriggered = false)
        {
            _currentTarget = null;
            _activePrompt = "";

            if (playerCamera == null) return;

            float maxDist = isThirdPerson ? interactDistance + thirdPersonDistance : interactDistance;
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

            // 1. Raycast direct line of sight check
            if (Physics.Raycast(ray, out RaycastHit hit, maxDist))
            {
                _currentTarget = hit.collider.GetComponentInParent<IInteractable>();
                if (_currentTarget != null)
                {
                    _activePrompt = _currentTarget.PromptLabel;
                }
            }

            // 2. Proximity fallback (e.g. large interactables where direct raycast might miss)
            if (_currentTarget == null && string.IsNullOrEmpty(_activePrompt))
            {
                Collider[] nearby = Physics.OverlapSphere(transform.position, proximityRadius);
                foreach (Collider col in nearby)
                {
                    var interactable = col.GetComponentInParent<IInteractable>();
                    if (interactable != null && !string.IsNullOrEmpty(interactable.PromptLabel))
                    {
                        // Ensure target is in front of the camera and not obstructed by solid walls
                        Vector3 targetPos = col.transform.position;
                        Vector3 eyePos = playerCamera.transform.position;
                        Vector3 toTarget = targetPos - eyePos;

                        if (toTarget.sqrMagnitude < 0.001f || Vector3.Dot(playerCamera.transform.forward, toTarget.normalized) > 0.05f)
                        {
                            if (!Physics.Linecast(eyePos, targetPos, out RaycastHit wallHit) ||
                                wallHit.collider.GetComponentInParent<IInteractable>() == interactable)
                            {
                                _currentTarget = interactable;
                                _activePrompt = interactable.PromptLabel;
                                break;
                            }
                        }
                    }
                }
            }

            // 3. Dispatch interaction when triggered by input provider
            if (interactTriggered)
            {
                if (_currentTarget != null)
                {
                    _currentTarget.Interact(gameObject);
                }
            }
        }
    }
}
