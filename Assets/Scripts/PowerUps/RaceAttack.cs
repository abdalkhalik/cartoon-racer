using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    // One use can produce three peels, a blast, or a sheet of ice.
    // Keep one identity for all its contacts and audit results.
    public sealed class RaceAttack
    {
        public PowerUpUser Owner { get; private set; }
        public readonly PowerUpType Type;
        public bool Cancelled;

        // The one victim of an attack that locks on: since when they are warned, and whether they have got out of it.
        internal float WarnedAt = -1;
        internal bool Dodged;
        readonly HashSet<PowerUpUser> _marked = new HashSet<PowerUpUser>();
        public bool Mark(PowerUpUser victim) => _marked.Add(victim);
        public bool Marked(PowerUpUser victim) => _marked.Contains(victim);
        public int Count => _marked.Count;

        /// <summary>The racer drives on in another vehicle (relay): the same person has fired it, or has been hit by it.</summary>
        internal void Handover(PowerUpUser old, PowerUpUser next)
        {
            if (Owner == old) Owner = next;
            if (_marked.Remove(old)) _marked.Add(next);
        }
        static int _serial;
        readonly int _id = ++_serial;
        bool _blocked;

        public RaceAttack(PowerUpUser owner, PowerUpType type)
        {
            Owner = owner;
            Type = type;
            Log("shot", "");
        }

        public void Hit(PowerUpUser victim, float warning) =>
            Log("hit", warning <= 0
                ? $"{victim.Progress.GridSlot} contact=immediate"
                : $"{victim.Progress.GridSlot} warn={warning:F3}");

        public void Miss(string reason)
        {
            if (_blocked) return;
            _blocked = true;
            Log("blocked", reason);
        }

        void Log(string action, string detail)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (AutoShot.Active && Owner && RaceManager.Instance && GameDirector.Instance)
                Debug.Log($"AUDIT {action} {GameDirector.Instance.CurrentLevel} {Owner.Progress.GridSlot} {Type} {RaceManager.Instance.RaceTime:F2} {detail} id={_id}");
#endif
        }
    }
}
