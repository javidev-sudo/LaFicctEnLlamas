using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Ignites a hidden fire effect the first time the player enters this trigger volume.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class BathroomFireTrigger : MonoBehaviour
    {
        [SerializeField] private GameObject fireRoot;
        [SerializeField] private bool triggerOnce = true;
        [Tooltip("Off in the fire drill: entering only starts the drill event, the fire appears elsewhere (auditorium).")]
        [SerializeField] private bool igniteLocalFire = true;

        /// <summary>Raised the first time the player enters the restroom (the fire drill listens to it).</summary>
        public static event System.Action<BathroomFireTrigger> PlayerEntered;

        private bool _ignited;

        public bool IsIgnited => _ignited;

        public void Configure(GameObject fire)
        {
            fireRoot = fire;
            if (fireRoot != null) fireRoot.SetActive(false);
        }

        private void Awake()
        {
            var col = GetComponent<BoxCollider>();
            col.isTrigger = true;
            if (fireRoot != null) fireRoot.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_ignited && triggerOnce) return;
            if (!IsPlayer(other)) return;
            if (!igniteLocalFire)
            {
                _ignited = true;
                PlayerEntered?.Invoke(this);
                return;
            }
            Ignite();
            PlayerEntered?.Invoke(this);
        }

        [ContextMenu("Encender fuego (prueba)")]
        public void Ignite()
        {
            if (fireRoot == null) return;
            _ignited = true;
            fireRoot.SetActive(true);
            foreach (var ps in fireRoot.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Play(true);
            }
        }

        private static bool IsPlayer(Collider other)
        {
            if (other.CompareTag("Player")) return true;
            return other.GetComponentInParent<PlayerLocomotion>() != null;
        }
    }
}
