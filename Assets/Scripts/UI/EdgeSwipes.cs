using UnityEngine;

namespace CartoonRacer
{
    /// <summary>
    /// Android reads a swipe that starts at the left or right edge of the screen as "Back". Both
    /// thumbs rest there while driving, so the lower part of the two edges belongs to the game as
    /// long as the driving controls take touches. Everywhere else the gesture works as usual.
    /// Android takes only 200 dp of each edge from an app, except while its system bars are hidden
    /// and come back by a swipe, and that is how this game runs (androidSystemBarsBehavior 2).
    /// </summary>
    public static class EdgeSwipes
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        const int FirstVersionWithGestures = 29;

        static volatile bool _kept;      // also written by Android's own thread
        static int _width, _height;
        static int _sdk;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _kept = false;
            _width = _height = 0;
        }
#endif

        /// <summary>Cheap enough for every frame: Android is only told when something changed.</summary>
        public static void KeepForDriving(bool keep)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            int width = Screen.width, height = Screen.height;
            if (keep == _kept && (!keep || (width == _width && height == _height))) return;
            _kept = keep;
            _width = width;
            _height = height;
            Tell(keep);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void Tell(bool keep)
        {
            try
            {
                if (_sdk == 0)
                {
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        _sdk = version.GetStatic<int>("SDK_INT");
                }
                if (_sdk < FirstVersionWithGestures) return;

                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                    if (activity == null) return;
                    // Views may only be changed on Android's own thread.
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() => SetEdges(activity, keep)));
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[EdgeSwipes] " + e.Message);
            }
        }

        static void SetEdges(AndroidJavaObject activity, bool keep)
        {
            try
            {
                using (activity)
                using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                using (var view = window.Call<AndroidJavaObject>("getDecorView"))
                using (var edges = new AndroidJavaObject("java.util.ArrayList"))
                {
                    if (keep)
                    {
                        // The view's own pixels: the game may draw at another resolution.
                        int width = view.Call<int>("getWidth"), height = view.Call<int>("getHeight");
                        if (width <= 0 || height <= 0) { _kept = false; return; }   // not laid out yet: ask again
                        int side = width / 6, top = height / 4;
                        using (var left = new AndroidJavaObject("android.graphics.Rect", 0, top, side, height))
                            edges.Call<bool>("add", left);
                        using (var right = new AndroidJavaObject("android.graphics.Rect", width - side, top, width, height))
                            edges.Call<bool>("add", right);
                    }
                    view.Call("setSystemGestureExclusionRects", edges);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[EdgeSwipes] " + e.Message);
            }
        }
#endif
    }
}
