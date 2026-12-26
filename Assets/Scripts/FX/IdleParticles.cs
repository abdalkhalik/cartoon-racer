using System.Collections.Generic;
using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Leaves particle systems out of the picture while they have no particles. Unity sorts and sets up every
    /// playing system in view, an empty one too, and a field of cars has about fifty of them.
    /// Only for systems whose particles are thrown by code (<c>Emit</c>): one that emits by itself needs its
    /// renderer to keep going.
    /// </summary>
    [DefaultExecutionOrder(500)] // after everything that throws particles in this frame
    public sealed class IdleParticles : MonoBehaviour
    {
        readonly List<ParticleSystem> _systems = new List<ParticleSystem>(8);
        readonly List<ParticleSystemRenderer> _renderers = new List<ParticleSystemRenderer>(8);

        /// <summary>Looks after <paramref name="system"/> from now on.</summary>
        public void Add(ParticleSystem system)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.enabled = system.particleCount > 0;
            _systems.Add(system);
            _renderers.Add(renderer);
        }

        void LateUpdate()
        {
            for (int i = 0; i < _systems.Count; i++)
            {
                if (_systems[i] == null) continue;
                bool any = _systems[i].particleCount > 0;
                if (_renderers[i].enabled != any) _renderers[i].enabled = any;
            }
        }
    }
}
