using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace CartoonRacer
{
    /// <summary>
    /// Keeps Android's status bar and button bar out of the picture. Unity hides both when the app
    /// starts, but Android 11 can lose that request while the game is still loading or after an app
    /// switch (seen on a Redmi Note 8 Pro), and then the button bar covers the right edge of the HUD.
    /// Screen.fullScreen still says "true" in that state, so Android itself is asked. Bars that the
    /// player swipes in for a moment do not count as visible and stay as long as Android shows them.
    /// </summary>
    public static class SystemBars
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const AndroidWindowInsets.Type Bars =
            AndroidWindowInsets.Type.StatusBars | AndroidWindowInsets.Type.NavigationBars;

        static bool _failed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _failed = false;
        }
#endif

        /// <summary>Asks Android whether a bar is showing and hides it. Meant for about once a second.</summary>
        public static void KeepHidden()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_failed) return;
            try
            {
                // In split screen the bars belong to the system, not to one of the two apps.
                if (AndroidApplication.isInMultiWindowMode) return;

                AndroidWindowInsets insets = AndroidApplication.currentWindowInsets;
                if (insets == null) return;
                if (!insets.IsVisible(AndroidWindowInsets.Type.StatusBars)
                    && !insets.IsVisible(AndroidWindowInsets.Type.NavigationBars)) return;

                insets.SetSystemBarsBehavior(AndroidWindowInsets.SystemBarsBehavior.ShowTransientBarsBySwipe);
                insets.Hide(Bars);
            }
            catch (System.Exception e)
            {
                _failed = true;      // one line in the log, not one every second
                Debug.LogWarning("[SystemBars] " + e.Message);
            }
#endif
        }
    }
}
