using System.Collections.Generic;
using UnityEngine;
using FicctModulo236.Architecture;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Interactive elevator controller for one of the two Módulo 236 elevators.
    /// Supports calling from any floor (0..4), smooth cab travel, sliding doors,
    /// and floor selection inside the cab.
    /// </summary>
    public sealed class ElevatorController : MonoBehaviour
    {
        [SerializeField] private int elevatorIndex;
        [SerializeField] private float travelSpeed = 3.6f;
        [SerializeField] private float doorSlideSpeed = 2.6f;
        [SerializeField] private float doorStayOpenSeconds = 4.0f;

        [SerializeField] private Transform _cab;
        [SerializeField] private Transform _cabDoorL;
        [SerializeField] private Transform _cabDoorR;
        [SerializeField] private List<ShaftDoorPair> _shaftDoors = new List<ShaftDoorPair>();

        private int _currentFloor;
        private int _targetFloor;
        private float _doorOpenAmount; // 0 = closed, 1 = open
        private bool _doorsOpening;
        private float _openTimer;
        private bool _isMoving;

        private CharacterController _cachedPlayer;

        public int CurrentFloor => _currentFloor;
        public int ElevatorIndex => elevatorIndex;
        public bool HasValidBindings => _cab != null && _cabDoorL != null && _cabDoorR != null && _shaftDoors.Count == BuildingSpec.FloorCount;

        public void Initialize(
            int index,
            Transform cab,
            Transform cabDoorL,
            Transform cabDoorR,
            List<ShaftDoorPair> shaftDoors)
        {
            elevatorIndex = index;
            _cab = cab;
            _cabDoorL = cabDoorL;
            _cabDoorR = cabDoorR;
            _shaftDoors.Clear();
            if (shaftDoors != null)
                _shaftDoors.AddRange(shaftDoors);
        }

        public void CallToFloor(int floor)
        {
            floor = Mathf.Clamp(floor, 0, BuildingSpec.FloorCount - 1);
            if (_currentFloor == floor && !_isMoving)
            {
                _doorsOpening = true;
                _openTimer = doorStayOpenSeconds;
                return;
            }

            _targetFloor = floor;
            _doorsOpening = false;
            _isMoving = true;
        }

        public void CycleNextFloor()
        {
            int next = (_currentFloor + 1) % BuildingSpec.FloorCount;
            CallToFloor(next);
        }

        private void Update()
        {
            if (_cab == null) return;

            if (_isMoving)
            {
                // Close doors before moving
                if (_doorOpenAmount > 0.01f)
                {
                    _doorOpenAmount = Mathf.MoveTowards(_doorOpenAmount, 0f, Time.deltaTime * doorSlideSpeed);
                    ApplyDoorPositions();
                    return;
                }

                float targetY = BuildingSpec.FloorY(_targetFloor);
                Vector3 pos = _cab.localPosition;
                float prevY = pos.y;
                pos.y = Mathf.MoveTowards(pos.y, targetY, Time.deltaTime * travelSpeed);
                _cab.localPosition = pos;
                SyncPlayerPassenger(pos.y - prevY);

                int approxFloor = Mathf.RoundToInt(pos.y / BuildingSpec.FloorHeight);
                if (approxFloor != _currentFloor)
                    _currentFloor = Mathf.Clamp(approxFloor, 0, BuildingSpec.FloorCount - 1);

                if (Mathf.Abs(pos.y - targetY) < 0.01f)
                {
                    pos.y = targetY;
                    _cab.localPosition = pos;
                    _currentFloor = _targetFloor;
                    _isMoving = false;
                    _doorsOpening = true;
                    _openTimer = doorStayOpenSeconds;
                }
            }
            else if (_doorsOpening)
            {
                _doorOpenAmount = Mathf.MoveTowards(_doorOpenAmount, 1f, Time.deltaTime * doorSlideSpeed);
                ApplyDoorPositions();
                _openTimer -= Time.deltaTime;
                if (_openTimer <= 0f)
                    _doorsOpening = false;
            }
            else if (_doorOpenAmount > 0.001f)
            {
                _doorOpenAmount = Mathf.MoveTowards(_doorOpenAmount, 0f, Time.deltaTime * doorSlideSpeed);
                ApplyDoorPositions();
            }
        }

        private void ApplyDoorPositions()
        {
            float slide = _doorOpenAmount * 0.48f;
            if (_cabDoorL != null) _cabDoorL.localPosition = new Vector3(_cabDoorL.localPosition.x, _cabDoorL.localPosition.y, -0.275f - slide);
            if (_cabDoorR != null) _cabDoorR.localPosition = new Vector3(_cabDoorR.localPosition.x, _cabDoorR.localPosition.y, 0.275f + slide);

            for (int f = 0; f < _shaftDoors.Count; f++)
            {
                var pair = _shaftDoors[f];
                float floorSlide = (f == _currentFloor) ? slide : 0f;
                if (pair.left != null) pair.left.localPosition = new Vector3(pair.left.localPosition.x, pair.left.localPosition.y, -0.275f - floorSlide);
                if (pair.right != null) pair.right.localPosition = new Vector3(pair.right.localPosition.x, pair.right.localPosition.y, 0.275f + floorSlide);
            }
        }

        private void SyncPlayerPassenger(float deltaY)
        {
            if (Mathf.Abs(deltaY) < 0.0001f) return;
            if (_cachedPlayer == null)
                _cachedPlayer = FindAnyObjectByType<CharacterController>();
            if (_cachedPlayer == null) return;

            Vector3 p = _cachedPlayer.transform.position;
            Vector3 c = _cab.position;
            if (Mathf.Abs(p.x - c.x) <= 0.95f && Mathf.Abs(p.z - c.z) <= 0.95f && p.y >= c.y - 0.5f && p.y <= c.y + 2.6f)
            {
                _cachedPlayer.Move(new Vector3(0f, deltaY, 0f));
            }
        }
    }
}
