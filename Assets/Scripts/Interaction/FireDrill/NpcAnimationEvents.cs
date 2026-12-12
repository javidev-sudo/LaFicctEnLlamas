using UnityEngine;

namespace FicctModulo236.Interaction
{
    /// <summary>
    /// Receives the Starter Assets clip events (footsteps / landing) on NPC bodies so Unity does not log
    /// "AnimationEvent has no receiver" errors. NPCs are silent on purpose (22 people would be noisy).
    /// </summary>
    public sealed class NpcAnimationEvents : MonoBehaviour
    {
        private void OnFootstep(AnimationEvent animationEvent) { }
        private void OnLand(AnimationEvent animationEvent) { }
    }
}
