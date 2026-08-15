using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Trigger gate across the road. Checkpoint 0 doubles as the start/finish line, and passing
    /// them in order is what stops anyone from shortcutting backwards around the loop.
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        public int Index;
        public int WaypointIndex;
        public bool IsFinishLine;

        void OnTriggerEnter(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var progress = rb.GetComponent<RacerProgress>();
            if (progress == null) return;

            var manager = RaceManager.Instance;
            if (manager != null) manager.OnCheckpointPassed(progress, this);
        }
    }
}
