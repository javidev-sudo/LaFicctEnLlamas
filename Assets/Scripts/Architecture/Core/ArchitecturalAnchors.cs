using System;
using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Pure architectural data component marking a door pivot hinge and its target swing angle.
    /// Free of gameplay and interaction dependencies.
    /// </summary>
    public sealed class DoorHingeAnchor : MonoBehaviour
    {
        public float openAngle = 85f;
    }

    /// <summary>
    /// Pure architectural data component marking a room volume where a fire event starts
    /// when the player walks in. Free of gameplay and interaction dependencies.
    /// </summary>
    public sealed class FireZoneAnchor : MonoBehaviour
    {
        public int floor;
        public Vector3 triggerSize = Vector3.one;
        public float floorOffsetY;
    }

    [Serializable]
    public struct ShaftDoorPair
    {
        public Transform left;
        public Transform right;
    }

    [Serializable]
    public struct FloorButtonAnchor
    {
        public int floor;
        public GameObject buttonPanel;
    }

    /// <summary>
    /// Pure architectural data component holding references to elevator geometric assemblies.
    /// Free of gameplay and interaction dependencies.
    /// </summary>
    public sealed class ElevatorShaftAnchor : MonoBehaviour
    {
        public int elevatorIndex;
        public Transform cab;
        public Transform cabDoorL;
        public Transform cabDoorR;
        public List<ShaftDoorPair> shaftDoors = new List<ShaftDoorPair>();
        public GameObject cabButtonPanel;
        public List<FloorButtonAnchor> callPanels = new List<FloorButtonAnchor>();
    }
}
