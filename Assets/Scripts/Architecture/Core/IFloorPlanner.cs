namespace FicctModulo236.Architecture
{
    /// <summary>
    /// Strategy interface for calculating floor plan layouts in pure C#
    /// without instantiating GameObjects or touching Unity scene hierarchy.
    /// Inspired by ProceduralToolkit's planner interfaces.
    /// </summary>
    public interface IFloorPlanner
    {
        int TargetFloor { get; }
        FloorPlanData Plan();
    }
}
