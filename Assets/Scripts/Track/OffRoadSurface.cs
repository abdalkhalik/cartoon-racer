using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Marks a surface that is not the racing line — the grass shoulders and the outer ground slab.
    /// <see cref="CarController"/> checks for this under its wheels and bleeds off speed and grip,
    /// so cutting a corner across the grass costs you time.
    /// </summary>
    public class OffRoadSurface : MonoBehaviour
    {
        [Tooltip("Top speed multiplier while driving on this surface.")]
        public float SpeedMultiplier = 0.78f;

        [Tooltip("Extra rolling resistance applied on this surface.")]
        public float ExtraDrag = 1.8f;

        [Tooltip("Tyre grip multiplier while a wheel is on this surface.")]
        public float Grip = 0.8f;
    }
}
