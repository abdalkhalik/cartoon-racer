using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Small helpers for assembling objects out of Unity primitives. Every visual in the game is
    /// built from these, which keeps the project asset-free and easy to re-theme.
    /// </summary>
    public static class Build
    {
        public static GameObject Empty(string name, Transform parent = null, Vector3 localPos = default(Vector3))
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        /// <summary>Creates a coloured primitive. Colliders are stripped unless explicitly asked for.</summary>
        public static GameObject Part(string name, PrimitiveType type, Transform parent,
                                      Vector3 localPos, Vector3 localScale, Material material,
                                      Vector3 euler = default(Vector3), bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;

            var col = go.GetComponent<Collider>();
            if (col != null && !keepCollider) SafeDestroy(col);

            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = localScale;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && material != null)
            {
                mr.sharedMaterial = material;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return go;
        }

        public static GameObject Part(string name, PrimitiveType type, Transform parent,
                                      Vector3 localPos, Vector3 localScale, Color color,
                                      Vector3 euler = default(Vector3), bool keepCollider = false)
        {
            return Part(name, type, parent, localPos, localScale, MatFactory.Solid(color), euler, keepCollider);
        }

        /// <summary>A box with a collider, used for scenery the cars can crash into.</summary>
        public static GameObject SolidBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color, Vector3 euler = default(Vector3))
        {
            return Part(name, PrimitiveType.Cube, parent, localPos, localScale, color, euler, true);
        }

        /// <summary>Trigger volume with no renderer — checkpoints, slow zones, finish lines.</summary>
        public static GameObject TriggerBox(string name, Transform parent, Vector3 localPos, Vector3 size, Quaternion rot)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            return go;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            for (int i = 0; i < go.transform.childCount; i++)
                SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
        }

        /// <summary>
        /// Drops the shadow pass on small decorative parts. Build.Part turns shadows on for
        /// everything, and with five racers on screen the little bits (goggles, gloves, trim)
        /// cost far more in shadow draws than they are worth on a phone GPU.
        /// </summary>
        public static void NoShadowRecursive(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public static void SetColorRecursive(GameObject go, Material material)
        {
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = material;
        }

        public static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        /// <summary>Builds a mesh from raw arrays and hangs it on a new child object.</summary>
        public static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, bool addCollider, bool convex = false)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            if (addCollider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = convex;
            }
            return go;
        }

        /// <summary>Cheap cartoon "poof" of a scale bounce; returns the coroutine-friendly curve value.</summary>
        public static float Bounce(float t)
        {
            // Overshoots once then settles — used for pop-in animations.
            return 1f + Mathf.Sin(t * Mathf.PI * 2f) * Mathf.Exp(-t * 4f) * 0.35f;
        }
    }
}
