using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Runtime setup of the fire drill scene. During class time the classroom doors are open,
    /// so people can walk in and out of rooms (door leaves are excluded from the NavMesh bake).
    /// </summary>
    public sealed class FireDrillBootstrap : MonoBehaviour
    {
        [SerializeField] private bool openUnlockedDoorsOnStart = true;

        private void Start()
        {
            if (!openUnlockedDoorsOnStart) return;
            foreach (var door in FindObjectsByType<DoorController>(FindObjectsInactive.Exclude))
            {
                if (!door.IsOpen && !door.IsLocked)
                    door.Toggle();
            }
        }
    }
}
