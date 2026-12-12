using UnityEngine;

namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Strategy interface for constructing floor geometry from a FloorPlanData specification.
    /// Pure constructor: reads clean data contracts and instantiates physical geometry
    /// without hardcoded spatial calculations.
    /// </summary>
    public interface IFloorConstructor
    {
        GameObject Construct(Transform parent, FloorPlanData plan, MaterialLibrary mats);
    }
}
