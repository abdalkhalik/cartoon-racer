#if UNITY_STANDALONE || UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace CartoonRacer
{
    public partial class AutoShot
    {
        static bool ShouldCaptureWorld(RaceManager race, int count)
        {
            var p = race.PlayerProgress;
            if (p.Finished || p.RoadIndex < 0 || p.Lap <= count || race.RaceTime < 2) return false;
            var world = race.Track.World;
            if (world.Bridge != null)
            {
                int ahead = world.Bridge.Distance(p.RoadIndex);
                return ahead >= 5 && ahead <= 7;
            }
            if (world.TideOpen || race.Track.Definition.Name == "Candy Bay" || race.Track.Definition.Name == "Palm Cove")
            {
                int delta = race.Track.Root.GetComponent<CourseEvents>().Signs[0] - p.RoadIndex;
                return delta >= 19 && delta <= 21;
            }
            return race.RaceTime - p.CurrentLapStartTime > 8 && p.CheckpointsPassed % race.Track.Checkpoints.Count >= 3;
        }

        // Bound each solid pier by a horizontal disc. Test the full road segments,
        // including the closing segment, even when this seed never hit a support.
        static bool CheckRiverClearance(BuiltTrack track)
        {
            int count = 0;
            float clearance = float.PositiveInfinity;
            var points = track.Waypoints.Points;
            foreach (var box in track.Root.GetComponentsInChildren<BoxCollider>(true))
            {
                if (box.name != "BridgePier" || !box.enabled || box.isTrigger) continue;
                count++;
                Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
                float radius = new Vector2(size.x, size.z).magnitude * .5f;
                Vector3 center = box.transform.TransformPoint(box.center);
                for (int i = 0; i < points.Count; i++)
                {
                    Vector3 delta = points[(i + 1) % points.Count] - points[i];
                    Vector3 offset = center - points[i];
                    offset.y = delta.y = 0f;
                    float t = Mathf.Clamp01(Vector3.Dot(offset, delta) / Mathf.Max(.0001f, delta.sqrMagnitude));
                    float gap = (offset - delta * t).magnitude - radius - track.Definition.Width * .5f;
                    clearance = Mathf.Min(clearance, gap);
                }
            }
            Debug.Log($"RIVER piers={count} clearance={clearance:F2}m");
            return count == RiversideMeshes.BridgePierLocalZs.Length && clearance > 0f;
        }

        static void CheckWorld(RaceManager race, int level)
        {
            var w = race.Track.World;
            var b = w.Bridge;
            var events = race.Track.Root.GetComponent<CourseEvents>();
            int expected = race.Mode == RaceMode.Relay || race.Mode == RaceMode.Knockout ? 3 : race.TotalLaps;
            bool needsTide = race.Track.Definition.Name == "Candy Bay" || race.Track.Definition.Name == "Palm Cove";
            bool needsWaves = race.Track.Definition.Vehicle.IsWater();
            bool needsBridge = race.Track.Definition.HasOverpass;
            bool stages = w.Seen == (1<<expected)-1 && w.Stage == expected && w.PeakLightChange >= .4f;
            bool bridge = !needsBridge || (b != null && b.Settled && (race.Mode == RaceMode.Knockout || b.Crossings > 0));
            bool tide = needsTide == w.TideOpen;
            if (needsTide)
            {
                try { tide &= events.CheckBranches() == 2; }
                catch (System.InvalidOperationException ex)
                {
                    Debug.LogError("WORLD FAIL route " + level + " " + ex.Message);
                    tide = false;
                }
            }
            bool waves = !needsWaves || w.PeakWaves > Levels.WaveAmplitudeFor(race.Track.Definition) * 1.1f;
            bool weather = Weather.PlannedKindFor(Weather.LevelIndex) == WeatherKind.Clear || w.PeakWeather > .65f;
            bool pass = stages && bridge && tide && waves && weather;
            if (race.Track.Definition.Theme == TrackTheme.Riverside)
                pass &= CheckRiverClearance(race.Track);
            if (expected>=2 && (level==16 || level==19 || level==20) && race.Mode!=RaceMode.Event)
            {
                pass &= events && events.StormPeak>.95f && events.TriggerMask!=0;
                Debug.Log($"FRONT {level} peak={events?.StormPeak} applications={events?.StormHits}");
            }
            Debug.Log($"WORLD {(pass?"PASS":"FAIL")} {race.Mode} {level} stages={w.Stage}/{expected} seen={w.Seen} light={w.PeakLightChange:F2} weather={w.PeakWeather:F2} waves={w.PeakWaves:F2} tide={w.TideOpen} bridge={b?.Settled ?? false} crossed={b?.Crossings ?? 0} contacts={b?.Contacts ?? 0} events={events?.TriggerMask ?? 0}");
        }

        static void CheckWorldReset(RaceManager race,int level)
        {
            var w = race.Track.World;
            bool ok = w.Stage == 1 && w.Seen == 1 && w.Light == 0 && Weather.LightShift == 0 &&
                !w.TideOpen && (w.Bridge == null || !w.Bridge.Broken && w.Bridge.Contacts == 0) &&
                (!race.Track.Definition.Vehicle.IsWater() ||
                Mathf.Approximately(WaterSurface.Amplitude,Levels.WaveAmplitudeFor(race.Track.Definition)));
            Debug.Log($"WORLD {(ok?"RESET":"FAIL RESET")} {race.Mode} {level}");
        }

        /// <summary>
        /// Stops the race for a moment and takes the same view without the distance haze, with it, and with it in the
        /// strongest weather of the level. The log says how much of the picture the haze takes 60 and 100 m ahead.
        /// </summary>
        IEnumerator PictureHaze(RaceManager race, int level)
        {
            string Share()
            {
                float start = RenderSettings.fogStartDistance, end = RenderSettings.fogEndDistance;
                return $"start={start:F0} end={end:F0} at60={Mathf.InverseLerp(start,end,60):F2} at100={Mathf.InverseLerp(start,end,100):F2}";
            }
            string name = race.Track.Definition.Name;
            while (race.RaceTime < 2.6f) yield return null;
            Time.timeScale = 0;
            yield return null;
            Debug.Log($"HAZE {level} {LookSettings.Current} {name}, start: {Share()}");
            RenderSettings.fog = false;
            yield return CaptureProof($"haze-{level}-off.png");
            RenderSettings.fog = true;
            yield return CaptureProof($"haze-{level}-on.png");
            Time.timeScale = 1;
            var kind = Weather.PlannedKindFor(level);
            if (kind != WeatherKind.Clear)
            {
                Weather.OverrideKind = kind;
                Weather.OverrideIntensity = Weather.PlannedPeakFor(level);
                yield return new WaitForSeconds(2.4f);
                Time.timeScale = 0;
                yield return null;
                Debug.Log($"HAZE {level} {LookSettings.Current} {name}, {Weather.Kind} {Weather.Intensity:F2}: {Share()}");
                yield return CaptureProof($"haze-{level}-weather.png");
                Time.timeScale = 1;
                Weather.OverrideKind = null;
                Weather.OverrideIntensity = 1;
            }
        }
    }
}
#endif
