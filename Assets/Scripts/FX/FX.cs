using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Particle helpers. Every effect is configured in code so the project needs no prefabs:
    /// exhaust puffs, boost flames, drift sparks, explosions, sparkles and finish-line confetti.
    /// </summary>
    public static class FX
    {
        /// <summary>Creates a configured, non-playing particle system attached to a parent.</summary>
        public static ParticleSystem Create(string name, Transform parent, Vector3 localPos, Color color,
                                            float startSize, float startSpeed, float lifetime,
                                            float rate, bool loop, float gravity = 0f)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = loop;
            main.duration = loop ? 2f : Mathf.Max(0.25f, lifetime);
            main.startLifetime = lifetime;
            main.startSpeed = startSpeed;
            main.startSize = startSize;
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            main.maxParticles = 400;

            var emission = ps.emission;
            emission.enabled = rate > 0f;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var curve = new AnimationCurve();
            curve.AddKey(0f, 1f);
            curve.AddKey(1f, 0f);
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = new ParticleSystem.MinMaxGradient(gradient);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MatFactory.Particle(color);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return ps;
        }

        /// <summary>Fire-and-forget burst that cleans itself up.</summary>
        public static ParticleSystem Burst(Vector3 position, Color color, int count,
                                           float speed, float size, float lifetime, float gravity = 0f)
        {
            var ps = Create("FX_Burst", null, Vector3.zero, color, size, speed, lifetime, 0f, false, gravity);
            ps.transform.position = position;

            var main = ps.main;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.duration = lifetime + 0.1f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ps.Play();
            Object.Destroy(ps.gameObject, lifetime + 1.2f);
            return ps;
        }

        /// <summary>Two-tone confetti shower used on the podium.</summary>
        public static ParticleSystem Confetti(Vector3 position, Color a, Color b, float duration = 6f)
        {
            var ps = Create("FX_Confetti", null, Vector3.zero, a, 0.45f, 9f, 3.4f, 90f, true, 0.9f);
            ps.transform.position = position + Vector3.up * 9f;

            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.duration = duration;
            main.loop = false;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 42f;
            shape.radius = 6f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = QuadMesh();

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            ps.Play();
            Object.Destroy(ps.gameObject, duration + 6f);
            return ps;
        }

        /// <summary>Continuous exhaust puff attached behind a car.</summary>
        public static ParticleSystem Exhaust(Transform parent, Vector3 localPos)
        {
            var ps = Create("FX_Exhaust", parent, localPos, new Color(0.85f, 0.85f, 0.9f, 0.6f),
                            0.35f, 1.6f, 0.7f, 14f, true, -0.05f);
            ps.Play();
            return ps;
        }

        /// <summary>Boost flame cone attached behind a car; call Play/Stop to toggle it.</summary>
        public static ParticleSystem Flames(Transform parent, Vector3 localPos, Color color)
        {
            var ps = Create("FX_Flames", parent, localPos, color, 0.9f, 7f, 0.45f, 70f, true, -0.4f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.25f;
            return ps;
        }

        public static ParticleSystem Sparks(Transform parent, Vector3 localPos, Color color)
        {
            var ps = Create("FX_Sparks", parent, localPos, color, 0.22f, 5f, 0.5f, 55f, true, 1.6f);
            return ps;
        }

        static Mesh _quad;
        static Mesh QuadMesh()
        {
            if (_quad != null) return _quad;
            _quad = new Mesh { name = "FX_Quad" };
            _quad.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f), new Vector3(0.5f,  0.5f, 0f)
            };
            _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            _quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            _quad.RecalculateNormals();
            return _quad;
        }
    }
}
