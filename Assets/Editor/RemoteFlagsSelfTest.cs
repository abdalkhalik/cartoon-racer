using System;
using CartoonRacer;
using UnityEditor;
using UnityEngine;

namespace CartoonRacerEditor
{
    /// <summary>
    /// Headless self-test for RemoteFlags JSON acceptance rules, caching, and Levels.IsUnlocked
    /// gating. Run via:
    /// Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod CartoonRacerEditor.RemoteFlagsSelfTest.Run
    /// Prints PASS/FAIL lines and exits 0 (pass) or 1 (fail) in batch mode.
    /// </summary>
    public static class RemoteFlagsSelfTest
    {
        const string UnlockedKey = "cr_unlocked";

        static int _passed;
        static int _failed;

        [MenuItem("Cartoon Racer/Remote Flags Self-Test")]
        public static void Run()
        {
            _passed = 0;
            _failed = 0;

            Debug.Log("===== REMOTE FLAGS SELF-TEST =====");

            TestJsonAcceptance();
            TestEndpointValidation();
            TestLevelsAndCaching();
            TestLiveEndpoints();

            Debug.Log("===== RESULT: " + _passed + " PASSED, " + _failed + " FAILED =====");

            if (Application.isBatchMode)
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        static void TestJsonAcceptance()
        {
            bool val;

            CheckParse("json_valid_true", 200, "{\"version\":1,\"unlockAllLevels\":true}", true, true);
            CheckParse("json_valid_false", 200, "{\"version\":1,\"unlockAllLevels\":false}", true, false);
            CheckParse("json_valid_whitespace_extra", 200, "{ \"version\": 1, \"unlockAllLevels\" : true, \"extra\": \"ok\" }", true, true);
            CheckParse("json_missing_key", 200, "{\"version\":1}", false, false);
            CheckParse("json_empty_object", 200, "{}", false, false);
            CheckParse("json_key_only_in_value", 200, "{\"msg\":\"unlockAllLevels\"}", false, false);
            CheckParse("json_garbage", 200, "not json at all {{{", false, false);
            CheckParse("json_empty", 200, "", false, false);
            CheckParse("json_whitespace", 200, "   \r\n\t ", false, false);
            CheckParse("json_null", 200, null, false, false);
            CheckParse("json_html_error_page", 200, "<!DOCTYPE html><html><body><h1>502 Bad Gateway</h1></body></html>", false, false);
            CheckParse("json_html_with_token", 200, "<html><body>\"unlockAllLevels\" error</body></html>", false, false);

            // Non-200 HTTP statuses must be rejected even when the body is valid JSON.
            Check("http_404_rejected", !RemoteFlags.TryParseResponse(404, "{\"version\":1,\"unlockAllLevels\":true}", out val),
                "expected 404 to be rejected");
            Check("http_500_rejected", !RemoteFlags.TryParseResponse(500, "{\"version\":1,\"unlockAllLevels\":true}", out val),
                "expected 500 to be rejected");
            Check("http_0_rejected", !RemoteFlags.TryParseResponse(0, "{\"version\":1,\"unlockAllLevels\":true}", out val),
                "expected status 0 to be rejected");
        }

        static void TestEndpointValidation()
        {
            Check("url_default_https", RemoteFlags.IsValidEndpointUrl(RemoteFlags.DefaultEndpoint),
                "default endpoint should be valid");
            Check("url_http_localhost", RemoteFlags.IsValidEndpointUrl("http://127.0.0.1:8080/config.json"),
                "http localhost override should be valid");
            Check("url_file_rejected", !RemoteFlags.IsValidEndpointUrl("file:///C:/config.json"),
                "file:// URL should be rejected");
            Check("url_ftp_rejected", !RemoteFlags.IsValidEndpointUrl("ftp://example.com/config.json"),
                "ftp:// URL should be rejected");
            Check("url_garbage_rejected", !RemoteFlags.IsValidEndpointUrl("not-a-url"),
                "non-URL should be rejected");
        }

        static void TestLevelsAndCaching()
        {
            bool hadUnlocked = PlayerPrefs.HasKey(UnlockedKey);
            int savedUnlocked = PlayerPrefs.GetInt(UnlockedKey, 0);
            bool hadRemote = PlayerPrefs.HasKey(RemoteFlags.CacheKey);
            int savedRemote = PlayerPrefs.GetInt(RemoteFlags.CacheKey, 0);

            int changedCount = 0;
            Action onChanged = () => changedCount++;

            try
            {
                PlayerPrefs.SetInt(UnlockedKey, 0);
                PlayerPrefs.DeleteKey(RemoteFlags.CacheKey);
                PlayerPrefs.Save();
                RemoteFlags.ReloadFromPrefs();

                RemoteFlags.Changed += onChanged;

                int lastLevel = Levels.All.Length - 1;

                // Default with no cached flag: false, normal campaign progression.
                Check("default_flag_false", !RemoteFlags.UnlockAllLevels, "expected false with no cached key");
                Check("default_level0_open", Levels.IsUnlocked(0), "level 0 must be unlocked");
                Check("default_level1_locked", !Levels.IsUnlocked(1), "level 1 must be locked");
                Check("default_last_locked", !Levels.IsUnlocked(lastLevel), "last level must be locked");
                Check("default_neg_invalid", !Levels.IsUnlocked(-1), "index -1 must be invalid");
                Check("default_oob_invalid", !Levels.IsUnlocked(Levels.All.Length), "index All.Length must be invalid");

                // Switch ON via valid 200 response.
                bool appliedTrue = RemoteFlags.TryApplyResponse(200, "{\"version\":1,\"unlockAllLevels\":true}");
                Check("apply_true_accepted", appliedTrue, "expected valid true response to be accepted");
                Check("apply_true_flag_on", RemoteFlags.UnlockAllLevels, "expected UnlockAllLevels true");
                Check("apply_true_changed_once", changedCount == 1, "expected Changed count 1, got " + changedCount);
                Check("apply_true_cached", PlayerPrefs.GetInt(RemoteFlags.CacheKey, -1) == 1, "expected cached pref 1");
                Check("apply_true_opens_level1", Levels.IsUnlocked(1), "level 1 should be open when switch is on");
                Check("apply_true_opens_last", Levels.IsUnlocked(lastLevel), "last level should be open when switch is on");
                Check("apply_true_neg_still_invalid", !Levels.IsUnlocked(-1), "index -1 must stay invalid");
                Check("apply_true_oob_still_invalid", !Levels.IsUnlocked(Levels.All.Length), "index All.Length must stay invalid");
                Check("apply_true_cr_unlocked_untouched",
                    PlayerPrefs.GetInt(UnlockedKey, -1) == 0 && Levels.HighestUnlocked == 0,
                    "cr_unlocked must remain 0");

                // Finishing a level that is only open via the switch must not advance real progress.
                int skippedLevel = Math.Min(5, lastLevel);
                bool advanced = Levels.UnlockNext(skippedLevel);
                Check("unlock_next_skipped_noop", !advanced && PlayerPrefs.GetInt(UnlockedKey, -1) == 0,
                    "UnlockNext on a switch-only level must not modify cr_unlocked");

                // Reloading from prefs simulates an offline restart keeping the last valid answer.
                RemoteFlags.ReloadFromPrefs();
                Check("offline_cache_persists_true", RemoteFlags.UnlockAllLevels, "cached true should persist across reload");

                // Bad responses must be ignored and must not clear the cached state or fire Changed.
                bool badStatus = RemoteFlags.TryApplyResponse(500, "{\"version\":1,\"unlockAllLevels\":false}");
                bool badBody = RemoteFlags.TryApplyResponse(200, "<html>error</html>");
                Check("bad_responses_ignored", !badStatus && !badBody && RemoteFlags.UnlockAllLevels && changedCount == 1,
                    "bad responses must not alter UnlockAllLevels or fire Changed");

                // Switch OFF via valid 200 response -> back to real progress.
                bool appliedFalse = RemoteFlags.TryApplyResponse(200, "{\"version\":1,\"unlockAllLevels\":false}");
                Check("apply_false_accepted", appliedFalse, "expected valid false response to be accepted");
                Check("apply_false_flag_off", !RemoteFlags.UnlockAllLevels, "expected UnlockAllLevels false");
                Check("apply_false_changed_twice", changedCount == 2, "expected Changed count 2, got " + changedCount);
                Check("apply_false_cached", PlayerPrefs.GetInt(RemoteFlags.CacheKey, -1) == 0, "expected cached pref 0");
                Check("apply_false_level0_open", Levels.IsUnlocked(0), "level 0 must stay unlocked");
                Check("apply_false_level1_locked", !Levels.IsUnlocked(1), "level 1 must lock again");
                Check("apply_false_last_locked", !Levels.IsUnlocked(lastLevel), "last level must lock again");
                Check("apply_false_cr_unlocked_untouched",
                    PlayerPrefs.GetInt(UnlockedKey, -1) == 0 && Levels.HighestUnlocked == 0,
                    "cr_unlocked must still be 0");

                // Repeating the same value must not fire Changed again.
                bool appliedSame = RemoteFlags.TryApplyResponse(200, "{\"version\":1,\"unlockAllLevels\":false}");
                Check("repeat_same_no_changed", appliedSame && changedCount == 2,
                    "expected Changed count to stay 2, got " + changedCount);
            }
            catch (Exception e)
            {
                _failed++;
                Debug.Log("FAIL exception: " + e.GetType().Name + ": " + e.Message);
            }
            finally
            {
                RemoteFlags.Changed -= onChanged;

                if (hadUnlocked) PlayerPrefs.SetInt(UnlockedKey, savedUnlocked);
                else PlayerPrefs.DeleteKey(UnlockedKey);

                if (hadRemote) PlayerPrefs.SetInt(RemoteFlags.CacheKey, savedRemote);
                else PlayerPrefs.DeleteKey(RemoteFlags.CacheKey);

                PlayerPrefs.Save();
                RemoteFlags.ReloadFromPrefs();
            }
        }

        // Real requests: the live file must parse, a missing page and an unreachable host must be
        // rejected without throwing. Uses the editor's background transport, polled with a cap.
        static void TestLiveEndpoints()
        {
            bool value = false;
            var live = Fetch(RemoteFlags.DefaultEndpoint);
            bool liveOk = live.ok && RemoteFlags.TryParseResponse(live.status, live.body, out value);
            Check("live_config_parses", liveOk, "live config rejected: status=" + live.status + " error=" + live.error);
            if (liveOk) Debug.Log("[RemoteFlagsSelfTest] live unlockAllLevels=" + value);

            var missing = Fetch("https://car-racer.zaabelworld.com/no-such-file.json");
            Check("live_404_rejected", !RemoteFlags.TryParseResponse(missing.status, missing.body, out value),
                "404 page accepted, status=" + missing.status);

            var down = Fetch("https://127.0.0.1:1/config.json");
            Check("unreachable_rejected", !down.ok && !RemoteFlags.TryParseResponse(down.status, down.body, out value),
                "unreachable host accepted, status=" + down.status);
        }

        const int LiveTimeoutSeconds = 5;   // same as the game's request timeout

        struct FetchResult { public bool ok; public long status; public string body; public string error; }

        static FetchResult Fetch(string url)
        {
            var r = new FetchResult();
            using (var req = UnityEngine.Networking.UnityWebRequest.Get(url))
            {
                req.timeout = LiveTimeoutSeconds;
                var op = req.SendWebRequest();
                var until = DateTime.UtcNow.AddSeconds(LiveTimeoutSeconds + 3);
                while (!op.isDone && DateTime.UtcNow < until) System.Threading.Thread.Sleep(20);
                r.ok = op.isDone && req.result == UnityEngine.Networking.UnityWebRequest.Result.Success;
                r.status = req.responseCode;
                r.body = op.isDone && req.downloadHandler != null ? req.downloadHandler.text : null;
                r.error = op.isDone ? req.error : "timed out";
                if (!op.isDone) req.Abort();
            }
            return r;
        }

        static void CheckParse(string name, long statusCode, string body, bool expectAccepted, bool expectValue)
        {
            bool value;
            bool accepted = RemoteFlags.TryParseResponse(statusCode, body, out value);
            bool ok = accepted == expectAccepted && (!expectAccepted || value == expectValue);
            Check(name, ok,
                "expected accepted=" + expectAccepted + (expectAccepted ? " value=" + expectValue : "")
                + ", got accepted=" + accepted + " value=" + value);
        }

        static void Check(string name, bool condition, string failDetail)
        {
            if (condition)
            {
                _passed++;
                Debug.Log("PASS " + name);
            }
            else
            {
                _failed++;
                Debug.Log("FAIL " + name + " (" + failDetail + ")");
            }
        }
    }
}
