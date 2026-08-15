using CartoonRacer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// One-click scene setup. Everything else in the game is generated at runtime, so the scene
    /// itself only needs a GameRoot, a camera and a light.
    /// </summary>
    public static class CartoonRacerSetup
    {
        const string LegacyCarPrefab = "Assets/Prefabs/Legacy_CartoonCar.prefab";

        [MenuItem("Cartoon Racer/Build Game Scene", false, 0)]
        public static void BuildGameScene()
        {
            var scene = EditorSceneManager.GetActiveScene();

            BackUpLegacyCar();
            RemoveLegacyObjects();

            // GameRoot drives everything.
            var existing = Object.FindAnyObjectByType<GameDirector>();
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var root = new GameObject("GameRoot");
            root.AddComponent<GameDirector>();

            SetUpCamera();
            SetUpLight();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[Cartoon Racer] Scene ready. Press Play to race.");
            Selection.activeGameObject = root;
        }

        [MenuItem("Cartoon Racer/Open Plan", false, 20)]
        public static void OpenPlan()
        {
            var path = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "plan.md");
            if (System.IO.File.Exists(path)) EditorUtility.OpenWithDefaultApp(path);
            else Debug.LogWarning("[Cartoon Racer] plan.md not found next to the Assets folder.");
        }

        static void BackUpLegacyCar()
        {
            var legacy = GameObject.Find("CartoonCar");
            if (legacy == null) return;
            if (System.IO.File.Exists(LegacyCarPrefab)) return;

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");

            PrefabUtility.SaveAsPrefabAsset(legacy, LegacyCarPrefab);
            Debug.Log("[Cartoon Racer] Kept a copy of the original hand-built car at " + LegacyCarPrefab);
        }

        static void RemoveLegacyObjects()
        {
            // The runtime CarVisualBuilder / TrackBuilder replace these hand-placed objects.
            string[] names = { "CartoonCar", "CartoonRoad" };
            for (int i = 0; i < names.Length; i++)
            {
                var go = GameObject.Find(names[i]);
                if (go != null) Object.DestroyImmediate(go);
            }
        }

        static void SetUpCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Sky;
            cam.fieldOfView = 62f;
            cam.farClipPlane = 600f;
            cam.transform.position = new Vector3(0f, 8f, -22f);
            cam.transform.rotation = Quaternion.Euler(12f, 0f, 0f);

            if (cam.GetComponent<CameraFollow>() == null) cam.gameObject.AddComponent<CameraFollow>();
        }

        static void SetUpLight()
        {
            Light sun = null;
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (int i = 0; i < lights.Length; i++)
                if (lights[i].type == LightType.Directional) { sun = lights[i]; break; }

            if (sun == null)
            {
                var go = new GameObject("Directional Light");
                sun = go.AddComponent<Light>();
                sun.type = LightType.Directional;
            }

            sun.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            sun.intensity = 1.35f;
            sun.color = new Color(1f, 0.97f, 0.88f);
            sun.shadows = LightShadows.Soft;
        }
    }
}
