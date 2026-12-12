using System.Collections.Generic;
using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Binds gameplay and interaction behaviors to pure architectural geometry assemblies.
    /// Inverts the dependency so Architecture never imports or couples to Interaction.
    /// </summary>
    public static class SceneGameplayBinder
    {
        public static void BindAll(GameObject worldRoot)
        {
            EnsureBuildingVisibility(worldRoot);
            BindDoors(worldRoot);
            BindElevators(worldRoot);
        }

        public static void EnsureBuildingVisibility(GameObject worldRoot)
        {
            if (worldRoot == null) return;
            var transforms = worldRoot.GetComponentsInChildren<Transform>(true);
            foreach (var t in transforms)
            {
                if (t.name == "ExteriorShell" || t.name == "Floor_0" || t.name == "UpperFloors" || t.name == "UpperFloorSlabs" || t.name.StartsWith("Floor_") || t.name.StartsWith("Slab_") || t.name.StartsWith("Ceiling_"))
                {
                    t.gameObject.SetActive(true);
                }
            }
        }

        public static void BindDoors(GameObject worldRoot)
        {
            var anchors = worldRoot.GetComponentsInChildren<DoorHingeAnchor>(true);
            foreach (var anchor in anchors)
            {
                var door = anchor.gameObject.AddComponent<DoorController>();
                door.Configure(anchor.openAngle);
                Object.DestroyImmediate(anchor);
            }
        }

        public static void BindElevators(GameObject worldRoot)
        {
            var anchors = worldRoot.GetComponentsInChildren<ElevatorShaftAnchor>(true);
            foreach (var anchor in anchors)
            {
                var controller = anchor.gameObject.AddComponent<ElevatorController>();
                controller.Initialize(anchor.elevatorIndex, anchor.cab, anchor.cabDoorL, anchor.cabDoorR, anchor.shaftDoors);

                if (anchor.cabButtonPanel != null)
                {
                    anchor.cabButtonPanel.AddComponent<ElevatorButtonInteractable>().Configure(controller, 0, true);
                }

                if (anchor.callPanels != null)
                {
                    foreach (var call in anchor.callPanels)
                    {
                        if (call.buttonPanel != null)
                        {
                            call.buttonPanel.AddComponent<ElevatorButtonInteractable>().Configure(controller, call.floor, false);
                        }
                    }
                }

                Object.DestroyImmediate(anchor);
            }
        }

        /// <summary>
        /// Turns every FireZoneAnchor into a player trigger that ignites a hidden fire.
        /// instantiateFire creates the fire object (the editor generator passes a prefab instantiator).
        /// </summary>
        public static int BindFireZones(GameObject worldRoot, System.Func<GameObject> instantiateFire)
        {
            if (worldRoot == null || instantiateFire == null) return 0;

            int count = 0;
            var anchors = worldRoot.GetComponentsInChildren<FireZoneAnchor>(true);
            foreach (var anchor in anchors)
            {
                var zone = anchor.gameObject;
                zone.layer = 2; // Ignore Raycast: keeps interaction raycasts working inside the room

                var col = zone.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = anchor.triggerSize;

                GameObject fire = instantiateFire();
                if (fire != null)
                {
                    Quaternion prefabRot = fire.transform.localRotation;
                    fire.name = "BathroomFire";
                    fire.transform.SetParent(zone.transform, false);
                    fire.transform.localPosition = new Vector3(0f, anchor.floorOffsetY, 0f);
                    fire.transform.localRotation = prefabRot;
                }

                zone.AddComponent<BathroomFireTrigger>().Configure(fire);
                Object.DestroyImmediate(anchor);
                count++;
            }
            return count;
        }
    }
}
