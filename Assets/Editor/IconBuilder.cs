using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

namespace CartoonRacerEditor
{
    /// <summary>Assign the checked-in Rivals artwork without regenerating or overwriting it.</summary>
    public static class IconBuilder
    {
        [MenuItem("Cartoon Racer/Apply App Icon")]
        public static void ApplyMenu()
        {
            EnsureIcons();
            AssetDatabase.SaveAssets();
        }

        public static void EnsureIcons()
        {
            var full = LoadIcon("AppIcon");
#if UNITY_ANDROID
            var background = LoadIcon("AppIcon_Background");
            var foreground = LoadIcon("AppIcon_Foreground");
            if (background.width != foreground.width)
                throw new BuildFailedException("Adaptive launcher icon layers must have matching dimensions.");

            Assign(AndroidPlatformIconKind.Legacy, full);
            Assign(AndroidPlatformIconKind.Round, full);
            // Android's layer order in Unity is background first, then foreground.
            Assign(AndroidPlatformIconKind.Adaptive, background, foreground);
#endif
        }

        static Texture2D LoadIcon(string name)
        {
            string path = "Assets/Icons/" + name + ".png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture || texture.width != texture.height)
                throw new BuildFailedException("Missing or non-square launcher artwork at " + path);
            return texture;
        }

#if UNITY_ANDROID
        static void Assign(PlatformIconKind kind, params Texture2D[] layers)
        {
            var slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            if (slots.Length == 0)
                throw new BuildFailedException("No Android launcher icon slots for " + kind);
            foreach (var slot in slots)
                slot.SetTextures(layers);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
            Debug.Log($"[IconBuilder] {kind} applied to {slots.Length} densities ({layers.Length} layers)");
        }
#endif
    }
}
