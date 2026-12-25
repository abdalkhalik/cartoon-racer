using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Releases the textures, meshes and materials the game builds in code when the player quits,
    /// while the graphics device still exists. Left to the engine's final teardown they were freed
    /// after the D3D12 device, which crashed the Windows player on exit after a level change.
    /// </summary>
    public static class FXShutdown
    {
        public static bool Quitting { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Hook()
        {
            Quitting = false;
            Application.quitting -= Release;
            Application.quitting += Release;
        }

        static void Release()
        {
            Quitting = true;
            SkidMarks.ReleaseForQuit();
            WaterWakeMarks.ReleaseForQuit();
            FX.ReleaseSharedMeshes();
            FXTextures.ReleaseAll();
            WaterSkyDecorator.ReleaseCachedMaterials();
            WeatherFX.Cleanup();
            EngineSounds.Release();
            MatFactory.ReleaseCachedMaterials();
        }
    }
}
