using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Scripting;

namespace CartoonRacer
{
    /// <summary>
    /// Fault-tolerant remote feature switch. Fetches a tiny JSON file in the background at startup
    /// (and at most once every 10 minutes on resume) so reviewers/testers can access every level
    /// without modifying real campaign progress. Offline or failing requests silently fall back
    /// to the last cached value, or false if none was ever received.
    /// </summary>
    public static class RemoteFlags
    {
        public const string DefaultEndpoint = "https://car-racer.zaabelworld.com/config.json";
        public const string CacheKey = "cr_remote_unlock_all";

        internal const int RequestTimeoutSeconds = 5;
        internal const double RefetchIntervalSeconds = 600d; // 10 minutes
        const string ArgRemoteConfig = "-remoteConfig";

        [Serializable]
        [Preserve]
        class RemoteConfigPayload
        {
            public int version;
            public bool unlockAllLevels;
        }

        static bool _loaded;
        static bool _unlockAllLevels;
        static bool _loggedFailure;
        static RemoteFlagsRunner _runner;

        /// <summary>Raised on the main thread whenever <see cref="UnlockAllLevels"/> changes.</summary>
        public static event Action Changed;

        /// <summary>
        /// True only when the server enabled the switch (live answer or last valid cached answer).
        /// Defaults to false so normal campaign progression applies when offline on first launch.
        /// </summary>
        public static bool UnlockAllLevels
        {
            get
            {
                EnsureLoaded();
                return _unlockAllLevels;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _loaded = false;
            _unlockAllLevels = false;
            _loggedFailure = false;
            _runner = null;
            Changed = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) return;
#endif
            try
            {
                EnsureLoaded();
                if (_runner != null) return;

                var go = new GameObject("RemoteFlags");
                go.hideFlags = HideFlags.HideInHierarchy;
                UnityEngine.Object.DontDestroyOnLoad(go);
                _runner = go.AddComponent<RemoteFlagsRunner>();
            }
            catch (Exception e)
            {
                LogFailureOnce("startup failed: " + e.Message);
            }
        }

        static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                _unlockAllLevels = PlayerPrefs.GetInt(CacheKey, 0) != 0;
            }
            catch (Exception e)
            {
                _unlockAllLevels = false;
                LogFailureOnce("failed to read cached value: " + e.Message);
            }
        }

        /// <summary>Re-reads the cached flag from PlayerPrefs (used by editor tests).</summary>
        public static void ReloadFromPrefs()
        {
            _loaded = false;
            EnsureLoaded();
        }

        /// <summary>
        /// Returns the endpoint URL, honoring <c>-remoteConfig &lt;url&gt;</c> when it is a valid
        /// http/https URL; otherwise returns <see cref="DefaultEndpoint"/>.
        /// </summary>
        public static string ResolveEndpoint()
        {
            try
            {
                string[] args = Environment.GetCommandLineArgs();
                if (args != null)
                {
                    for (int i = 0; i < args.Length - 1; i++)
                    {
                        if (string.Equals(args[i], ArgRemoteConfig, StringComparison.OrdinalIgnoreCase))
                        {
                            string candidate = args[i + 1];
                            if (IsValidEndpointUrl(candidate))
                                return candidate;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                LogFailureOnce("failed to read command line: " + e.Message);
            }

            return DefaultEndpoint;
        }

        /// <summary>True only for absolute http or https URLs.</summary>
        public static bool IsValidEndpointUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
        }

        /// <summary>
        /// Validates and parses an HTTP response. Accepted only when status is 200 and the body
        /// parses via JsonUtility into an object containing the "unlockAllLevels" key.
        /// </summary>
        public static bool TryParseResponse(long statusCode, string body, out bool unlockAllLevels)
        {
            unlockAllLevels = false;
            if (statusCode != 200) return false;
            return TryParseBody(body, out unlockAllLevels);
        }

        /// <summary>
        /// Validates and parses a raw JSON body. Accepted only when the raw text contains the
        /// "unlockAllLevels" key and JsonUtility parses it into <see cref="RemoteConfigPayload"/>.
        /// </summary>
        public static bool TryParseBody(string body, out bool unlockAllLevels)
        {
            unlockAllLevels = false;
            if (string.IsNullOrWhiteSpace(body)) return false;
            if (!HasJsonKey(body, "unlockAllLevels")) return false;

            try
            {
                var payload = JsonUtility.FromJson<RemoteConfigPayload>(body);
                if (payload == null) return false;
                unlockAllLevels = payload.unlockAllLevels;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Parses an HTTP response and, if valid, updates the in-memory value, persists it to
        /// PlayerPrefs, and raises <see cref="Changed"/> when the value changed.
        /// </summary>
        public static bool TryApplyResponse(long statusCode, string body)
        {
            bool parsed;
            if (!TryParseResponse(statusCode, body, out parsed))
                return false;

            EnsureLoaded();
            bool changed = _unlockAllLevels != parsed;
            _unlockAllLevels = parsed;

            bool skipPersist = false;
#if UNITY_STANDALONE || UNITY_EDITOR
            if (PromoShot.Active) skipPersist = true;
#endif
            if (!skipPersist)
            {
                try
                {
                    PlayerPrefs.SetInt(CacheKey, parsed ? 1 : 0);
                    PlayerPrefs.Save();
                }
                catch (Exception e)
                {
                    LogFailureOnce("failed to save cached value: " + e.Message);
                }
            }

            if (changed)
                RaiseChanged();

            return true;
        }

        static bool HasJsonKey(string json, string key)
        {
            string token = "\"" + key + "\"";
            int start = 0;
            while (true)
            {
                int idx = json.IndexOf(token, start, StringComparison.Ordinal);
                if (idx < 0) return false;
                int after = idx + token.Length;
                while (after < json.Length && char.IsWhiteSpace(json[after]))
                    after++;
                if (after < json.Length && json[after] == ':')
                    return true;
                start = after;
            }
        }

        static void RaiseChanged()
        {
            var handler = Changed;
            if (handler == null) return;
            try
            {
                handler();
            }
            catch (Exception e)
            {
                LogFailureOnce("Changed listener error: " + e.Message);
            }
        }

        internal static void LogFailureOnce(string reason)
        {
            if (_loggedFailure) return;
            _loggedFailure = true;
            Debug.Log("[RemoteFlags] " + reason);
        }

        internal static void ClearRunner(RemoteFlagsRunner runner)
        {
            if (_runner == runner)
                _runner = null;
        }
    }

    internal sealed class RemoteFlagsRunner : MonoBehaviour
    {
        bool _hasAttempted;
        bool _inFlight;
        DateTime _lastFetchUtc = DateTime.MinValue;
        UnityWebRequest _activeRequest;

        void Start()
        {
            TryStartFetch();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused)
                TryStartFetch();
        }

        void OnDestroy()
        {
            if (_activeRequest != null)
            {
                try { _activeRequest.Abort(); } catch (Exception) { }
                try { _activeRequest.Dispose(); } catch (Exception) { }
                _activeRequest = null;
            }
            _inFlight = false;
            RemoteFlags.ClearRunner(this);
        }

        void TryStartFetch()
        {
            if (_inFlight) return;

            DateTime now = DateTime.UtcNow;
            if (_hasAttempted)
            {
                double elapsed = (now - _lastFetchUtc).TotalSeconds;
                if (elapsed >= 0d && elapsed < RemoteFlags.RefetchIntervalSeconds)
                    return;
            }

            _hasAttempted = true;
            _lastFetchUtc = now;
            _inFlight = true;

            try
            {
                StartCoroutine(FetchRoutine());
            }
            catch (Exception e)
            {
                _inFlight = false;
                RemoteFlags.LogFailureOnce("could not start fetch coroutine: " + e.Message);
            }
        }

        IEnumerator FetchRoutine()
        {
            UnityWebRequest request = null;
            UnityWebRequestAsyncOperation op = null;

            try
            {
                string url = RemoteFlags.ResolveEndpoint();
                request = UnityWebRequest.Get(url);
                request.timeout = RemoteFlags.RequestTimeoutSeconds;
                _activeRequest = request;
                op = request.SendWebRequest();
            }
            catch (Exception e)
            {
                RemoteFlags.LogFailureOnce("fetch start failed: " + e.Message);
                if (request != null)
                {
                    if (_activeRequest == request) _activeRequest = null;
                    try { request.Dispose(); } catch (Exception) { }
                    request = null;
                }
                op = null;
            }

            if (op == null)
            {
                _inFlight = false;
                yield break;
            }

            try
            {
                yield return op;

                try
                {
                    HandleCompletedRequest(request);
                }
                catch (Exception e)
                {
                    RemoteFlags.LogFailureOnce("response handling failed: " + e.Message);
                }
            }
            finally
            {
                if (request != null)
                {
                    if (_activeRequest == request) _activeRequest = null;
                    try { request.Dispose(); } catch (Exception) { }
                }
                _inFlight = false;
            }
        }

        static void HandleCompletedRequest(UnityWebRequest request)
        {
            if (request == null)
            {
                RemoteFlags.LogFailureOnce("request was null");
                return;
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                RemoteFlags.LogFailureOnce("fetch failed (" + request.result + ", status=" + request.responseCode + "): " + request.error);
                return;
            }

            long status = request.responseCode;
            string body = request.downloadHandler != null ? request.downloadHandler.text : null;
            if (!RemoteFlags.TryApplyResponse(status, body))
                RemoteFlags.LogFailureOnce("ignored invalid config response (status=" + status + ")");
        }
    }
}
