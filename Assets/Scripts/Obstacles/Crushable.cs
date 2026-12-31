using UnityEngine;

namespace CartoonRacer
{
    // Monster wheels skip the solid response, but still require actual contact
    // with the physical core. The wider warning triggers never break an object.
    public sealed class Crushable : MonoBehaviour
    {
        Collider _core;
        internal bool Broken { get; private set; }

        // At racing speed ordinary tyres can snap a marker, never a rock or a barrier.
        void OnCollisionEnter(Collision hit)
        {
            if (Broken || !hit.rigidbody || hit.relativeVelocity.sqrMagnitude < 324 ||
                !TryGetComponent<CapsuleCollider>(out var cone) || cone.isTrigger ||
                !hit.rigidbody.TryGetComponent<CarController>(out _)) return;
            Broken = true;
            var b = cone.bounds;
            gameObject.SetActive(false);
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var saved = Random.state;
            HazardDebrisPool.SpawnBarrierDebris(b.center,transform.rotation,b.size.x,
                new Color(1,.34f,.08f),Color.white,b.min.y);
            Random.state = saved;
        }

        internal void Bind(Collider[] chassis)
        {
            foreach (var other in GetComponentsInChildren<Collider>())
            {
                if (!other.isTrigger && other.gameObject == gameObject) _core = other;
                foreach (var part in chassis) Physics.IgnoreCollision(part, other);
            }
        }

        internal bool RollOver(CarController truck, Collider shell)
        {
            if (truck.Machine != MachineId.MonsterTruck || truck.IsGhost || Broken ||
                !_core || !_core.enabled || !_core.gameObject.activeInHierarchy ||
                !shell.bounds.Intersects(_core.bounds)) return false;
            if (!Physics.ComputePenetration(shell, shell.transform.position, shell.transform.rotation,
                _core, transform.position, transform.rotation, out _, out _)) return false;

            Broken = true;
            var bounds = _core.bounds;
            var hit = bounds.center;
            bool cone = _core is CapsuleCollider;
            bool rock = _core is SphereCollider;
            var tint = cone ? new Color(1,.34f,.08f) : rock ? new Color(.43f,.40f,.36f) : new Color(.67f,.4f,.18f);
            // The object belongs to the current obstacle set. A restart rebuilds it.
            gameObject.SetActive(false);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                AudioManager.Play(SfxId.Break,hit);
                var saved = Random.state;
                FX.Burst(hit,tint,cone ? 10 : 22,5f,.46f,.43f);
                HazardDebrisPool.SpawnBarrierDebris(hit,truck.transform.rotation,bounds.size.x,tint,
                    cone ? Color.white : tint*.68f,bounds.min.y);
                Random.state = saved;
            }
            return true;
        }
    }
}
