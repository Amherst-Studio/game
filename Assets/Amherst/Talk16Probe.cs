#if AMHERST_TESTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static Amherst.WorldData;

// Self-test for ambient street chatter. Started with -amherstTest -detail -talk16Probe.
// Logs "PROBE PASS <what>" or "PROBE FAIL <what> <numbers>", saves daylight and night
// screenshots while a real bubble is visible into AMHERST_OUTPUT, and quits.
namespace Amherst
{
    public sealed partial class Homecoming
    {
        internal void Talk16ProbeTakeControl()
        {
            castHeld.Clear();
            castTaps.Clear();
            testThrottle = false;
            page = 0;
            mute = true;
            cleanFrame = false;
            inspecting = false;
            StreetSetStars(0);
        }

        internal void Talk16ProbeStand(Vector2 at, float bearing)
        {
            page = 0;
            Place(at, bearing);
            ParkPhysics();
            Vector2 away = at - Direction(bearing) * 28f;
            parked = away;
            parkedHeading = bearing;
            walking = true;
            cruise = hood = onFootView = false;
            speed = gaze = pitch = 0f;
            bodyAngle = heading = bearing;
            player = lastPose = at;
            Pose(1f);
            FolkReset();
        }

        internal void Talk16ProbeMoveOnFoot(Vector2 at, float bearing)
        {
            player = lastPose = at;
            bodyAngle = heading = bearing;
            gaze = 0f;
            pitch = 0f;
            speed = 0f;
            Pose(1f);
        }

        internal void Talk16ProbeAim(float bearing)
        {
            heading = yaw = bearing;
            gaze = 0f;
            pitch = 0f;
            Pose(1f);
        }

        internal void Talk16ProbeHold(Key key, bool down)
        {
            if (down) castHeld.Add(key);
            else castHeld.Remove(key);
        }

        internal void Talk16ProbeClearKeys()
        {
            castHeld.Clear();
            castTaps.Clear();
        }

        internal void Talk16ProbeSetPage(int p)
        {
            page = p;
        }

        internal bool Talk16ProbeClearSpot(Vector2 p)
        {
            return town != null && !town.Blocked(p, 0.25f) && !town.InBuilding(p);
        }

        internal bool Talk16ProbeQueued => town != null && town.Queued > 0;
    }

    public sealed class Talk16Probe : MonoBehaviour
    {
        static Talk16Probe talk16ProbeLive;
        int talk16Fails;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Talk16ProbeBoot()
        {
            if (talk16ProbeLive != null || !Valley.Has("-talk16Probe")) return;
            var go = new GameObject("Talk16 probe");
            DontDestroyOnLoad(go);
            talk16ProbeLive = go.AddComponent<Talk16Probe>();
        }

        void Start()
        {
            StartCoroutine(Talk16Run());
        }

        void OnDestroy()
        {
            if (talk16ProbeLive == this) talk16ProbeLive = null;
        }

        void Check(bool ok, string what, string numbers)
        {
            if (!ok) talk16Fails++;
            Debug.Log(ok ? "PROBE PASS " + what : "PROBE FAIL " + what + " " + numbers);
        }

        static string OutputFolder()
        {
            string dir = Environment.GetEnvironmentVariable("AMHERST_OUTPUT");
            if (string.IsNullOrEmpty(dir))
                dir = Path.Combine(Application.temporaryCachePath, "AmherstPlayCheck");
            Directory.CreateDirectory(dir);
            return dir;
        }

        static IEnumerator Settle(Homecoming game, int minFrames)
        {
            for (int i = 0; i < minFrames || game.Talk16ProbeQueued; i++)
                yield return null;
        }

        static bool FindNearbyFolk(Homecoming game, Talk16Host host, bool requireSpeakable, bool requireStandingOrWalking, out Talk16FolkInfo picked, System.Collections.Generic.HashSet<int> tried = null)
        {
            picked = default;
            int n = game.Talk16FolkCount;
            Vector2 me = game.Talk16Player;
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                if (!game.Talk16ReadFolk(i, out var info)) continue;
                if (requireSpeakable && !host.CanPersonSpeak(info.id)) continue;
                if (requireStandingOrWalking && info.sitting) continue;
                if (tried != null && tried.Contains(info.id)) continue;
                float dSq = (info.map - me).sqrMagnitude;
                if (dSq > 55f * 55f) continue;
                if (dSq < best)
                {
                    best = dSq;
                    picked = info;
                    found = true;
                }
            }
            return found;
        }

        static bool PlaceBesideFolk(Homecoming game, in Talk16FolkInfo info, float dist)
        {
            for (int k = 0; k < 16; k++)
            {
                float a = k * (Mathf.PI * 2f / 16f);
                Vector2 spot = info.map + Direction(a) * dist;
                if (!game.Talk16ProbeClearSpot(spot)) continue;
                game.Talk16ProbeMoveOnFoot(spot, Heading(info.map - spot));
                return true;
            }
            return false;
        }

        static void HoldCameraAtEdge(Homecoming game, Vector3 headW, Vector3 backDirXZ, float dist, float fovDeg, float aspect, float wantVpX)
        {
            Vector3 eye = new Vector3(headW.x, headW.y - 0.12f, headW.z) + backDirXZ * dist;
            Vector3 dirToHead = new Vector3(headW.x - eye.x, 0f, headW.z - eye.z);
            if (dirToHead.sqrMagnitude < 1e-4f) dirToHead = Vector3.forward;
            else dirToHead.Normalize();

            float tanHalfH = Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad) * aspect;
            // Positive rotation around +Y turns the camera clockwise (right), moving the head left in the viewport.
            // With level pitch, vp.x = 0.5 + 0.5 * (-tan(deltaYaw) / tanHalfH) == wantVpX.
            float deltaRad = Mathf.Atan((1f - 2f * wantVpX) * tanHalfH);
            Vector3 forward = Quaternion.AngleAxis(deltaRad * Mathf.Rad2Deg, Vector3.up) * dirToHead;
            game.HoldCamera(eye, eye + forward * 10f, fovDeg);
        }

        static IEnumerator EnsureActiveBubble(Homecoming game, Talk16Host host, HashSet<int> tried, float deadline)
        {
            if (host.Active) yield break;
            game.ReleaseCamera();
            game.Talk16ProbeClearKeys();

            // Try bumping a nearby speakable pedestrian first (urgent trigger, same as check 4).
            for (int go = 0; go < 6 && !host.Active && Valley.Time < deadline; go++)
            {
                if (!FindNearbyFolk(game, host, true, true, out var target, tried))
                    break;
                tried.Add(target.id);
                if (!PlaceBesideFolk(game, target, 1.45f)) continue;
                yield return null;
                yield return null;
                game.Talk16ProbeHold(Key.W, true);
                game.Talk16ProbeHold(Key.LeftShift, true);
                float approachStart = Valley.Time;
                while (!host.Active && Valley.Time - approachStart < 3.5f && Valley.Time < deadline)
                {
                    if (!game.Talk16ReadFolk(target.slot, out var cur) || cur.id != target.id) break;
                    game.Talk16ProbeAim(Heading(cur.map - game.Talk16Player));
                    yield return null;
                }
                game.Talk16ProbeClearKeys();
            }

            // Fallback: wait beside a nearby speakable pedestrian for an ordinary remark (same as check 3).
            Talk16FolkInfo watch = default;
            bool haveWatch = false;
            while (!host.Active && Valley.Time < deadline)
            {
                if (!haveWatch || !game.Talk16ReadFolk(watch.slot, out watch)
                    || (watch.map - game.Talk16Player).sqrMagnitude > 6.5f * 6.5f)
                {
                    if (FindNearbyFolk(game, host, true, false, out watch))
                    {
                        haveWatch = true;
                        PlaceBesideFolk(game, watch, 3.6f);
                    }
                }
                else
                {
                    game.Talk16ProbeAim(Heading(watch.map - game.Talk16Player));
                }
                yield return null;
            }
        }

        IEnumerator Talk16Run()
        {
            float startWall = Time.unscaledTime;
            while ((Homecoming.Game == null || !Homecoming.Game.Talk16Alive) && Time.unscaledTime - startWall < 60f)
                yield return null;

            var game = Homecoming.Game;
            if (game == null || !game.Talk16Alive)
            {
                Check(false, "game ready", "timeout");
                Application.Quit(3);
                yield break;
            }

            yield return null;
            game.Talk16ProbeTakeControl();

            while ((Talk16Host.Instance == null || !Talk16Host.Instance.LoadFinished) && Time.unscaledTime - startWall < 75f)
                yield return null;

            var host = Talk16Host.Instance;
            if (host == null || host.Failed)
            {
                Check(false, "nine categories of 64 lines loaded", "host=" + (host != null) + " fault=" + (host != null ? host.FaultReason : "null"));
                Application.Quit(3);
                yield break;
            }

            // Wait one frame for Talk16Host.Start to finish.
            while (!host.Ready && Time.unscaledTime - startWall < 80f) yield return null;

            string outDir = OutputFolder();

            // 1. All nine categories load with 64 lines each.
            int goodCats = 0;
            int minLines = int.MaxValue, maxLines = 0;
            for (int c = 0; c < Talk16Host.Talk16Categories; c++)
            {
                int cnt = host.LineCount(c);
                if (cnt == 64) goodCats++;
                if (cnt < minLines) minLines = cnt;
                if (cnt > maxLines) maxLines = cnt;
            }
            Check(goodCats == 9, "nine categories of 64 lines loaded", "good=" + goodCats + " min=" + minLines + " max=" + maxLines);

            // 2. No line repeats before 40 others of its category were said.
            int worstRepeatGap = int.MaxValue;
            int badRepeats = 0;
            var seenAt = new Dictionary<string, int>(64);
            for (int c = 0; c < Talk16Host.Talk16Categories; c++)
            {
                seenAt.Clear();
                for (int draw = 0; draw < 120; draw++)
                {
                    string line = host.PickLineForProbe(c);
                    if (string.IsNullOrEmpty(line)) { badRepeats++; continue; }
                    if (seenAt.TryGetValue(line, out int prev))
                    {
                        int othersBetween = draw - prev - 1;
                        if (othersBetween < worstRepeatGap) worstRepeatGap = othersBetween;
                        if (othersBetween < 40) badRepeats++;
                    }
                    seenAt[line] = draw;
                }
            }
            host.ResetHistory();
            Check(badRepeats == 0, "no line repeats within 40", "bad=" + badRepeats + " minOthersBetween=" + (worstRepeatGap == int.MaxValue ? -1 : worstRepeatGap));

            // Stand on foot in Downtown Amherst in daylight.
            var downtown = new Vector2(-389.5f, 1575f);
            Valley.RequestHour(12.5f, true);
            Valley.RequestWeather(0, true);
            game.Talk16ProbeStand(downtown, 0f);
            yield return Settle(game, 35);

            // Wait for downtown pedestrians to populate.
            float waitPop = Valley.Time;
            Talk16FolkInfo targetFolk = default;
            bool haveFolk = false;
            while (Valley.Time - waitPop < 10f && !haveFolk)
            {
                haveFolk = FindNearbyFolk(game, host, true, true, out targetFolk);
                if (!haveFolk) yield return null;
            }
            if (haveFolk) PlaceBesideFolk(game, targetFolk, 3.6f);
            yield return Settle(game, 10);

            // 3. Ordinary remark comes within 45 seconds beside a person (+ daylight screenshot).
            host.ResetState();
            float ordStart = Valley.Time;
            float ordLatency = -1f;
            bool dayShotTaken = false;
            while (Valley.Time - ordStart < 45f)
            {
                // Keep facing a nearby pedestrian if the current one walks past 6.5 m.
                if (!host.Active)
                {
                    if (!haveFolk || !game.Talk16ReadFolk(targetFolk.slot, out targetFolk)
                        || (targetFolk.map - game.Talk16Player).sqrMagnitude > 6.5f * 6.5f)
                    {
                        if (FindNearbyFolk(game, host, true, false, out targetFolk))
                        {
                            haveFolk = true;
                            PlaceBesideFolk(game, targetFolk, 3.6f);
                        }
                    }
                    else
                    {
                        game.Talk16ProbeAim(Heading(targetFolk.map - game.Talk16Player));
                    }
                }
                else
                {
                    bool isOrdinary = host.ActiveCategory != Talk16Category.Bumped
                        && host.ActiveCategory != Talk16Category.CarNear
                        && host.ActiveCategory != Talk16Category.Wanted;
                    if (isOrdinary && host.LastDrawnFrame >= Time.frameCount - 2)
                    {
                        if (ordLatency < 0f) ordLatency = Valley.Time - ordStart;
                        if (host.ActiveAlpha >= 0.95f)
                        {
                            ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "talk16-day.png"));
                            dayShotTaken = true;
                            for (int f = 0; f < 3; f++) yield return null;
                            break;
                        }
                    }
                }
                yield return null;
            }
            Check(ordLatency >= 0f && ordLatency <= 45f && dayShotTaken,
                "ordinary remark within 45 seconds",
                "latency=" + ordLatency.ToString("F2") + " dayShot=" + dayShotTaken + " folk=" + game.Talk16FolkCount);

            // Wait for the ordinary remark to finish before testing bump.
            float clearWait = Valley.Time;
            while (host.Active && Valley.Time - clearWait < 6f) yield return null;
            yield return null;

            // 4. Bumping gives a bumped line within one second.
            bool bumpPass = false;
            float bumpLatency = -1f;
            // Walkers step aside or leave, so one missed person proves nothing: try up to six.
            var tried = new System.Collections.Generic.HashSet<int>();
            for (int go = 0; go < 6 && !bumpPass; go++)
            {
                if (!FindNearbyFolk(game, host, true, true, out var bumpTarget, tried)) { yield return null; continue; }
                tried.Add(bumpTarget.id);
                if (!PlaceBesideFolk(game, bumpTarget, 1.45f)) continue;
                yield return null;
                yield return null;
                game.Talk16ProbeHold(Key.W, true);
                game.Talk16ProbeHold(Key.LeftShift, true);
                float approachStart = Valley.Time;
                float contactStart = -1f;
                while (Valley.Time - approachStart < 4.5f)
                {
                    if (!game.Talk16ReadFolk(bumpTarget.slot, out var cur) || cur.id != bumpTarget.id) break;
                    Vector2 to = cur.map - game.Talk16Player;
                    game.Talk16ProbeAim(Heading(to));
                    if (contactStart < 0f && to.sqrMagnitude <= 0.85f * 0.85f)
                        contactStart = Valley.Time;
                    if (host.Active && host.ActiveCategory == Talk16Category.Bumped && host.LastDrawnFrame >= Time.frameCount - 2)
                    {
                        bumpLatency = contactStart >= 0f ? Mathf.Max(0f, Valley.Time - contactStart) : 0f;
                        bumpPass = bumpLatency <= 1.0f;
                        break;
                    }
                    if (contactStart >= 0f && Valley.Time - contactStart > 1.3f) break;
                    yield return null;
                }
                game.Talk16ProbeClearKeys();
            }
            Check(bumpPass, "bumping gives bumped line within one second",
                "latency=" + bumpLatency.ToString("F2") + " active=" + host.Active + " cat=" + host.ActiveCategory);

            // 5. Bubble stays inside the screen when its person is at the edge.
            bool edgeOk = false;
            string edgeInfo = "no camera";
            var cam = Valley.Cam != null ? Valley.Cam : game.GameCamera;
            if (cam != null)
            {
                int testedEdges = 0;
                int nearEdgeConfirmed = 0;
                int edgeViolations = 0;
                float worstOut = 0f;
                int hudOverlaps = 0;
                float leftVpX = -1f, rightVpX = -1f;
                float realFov = cam.fieldOfView > 1f ? cam.fieldOfView : 53f;
                var edgeTried = new HashSet<int>();
                float edgeDeadline = Valley.Time + 45f;

                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    bool wantLeft = sideIdx == 0;
                    float wantVpX = wantLeft ? 0.06f : 0.94f;
                    bool measured = false;

                    for (int attempt = 0; attempt < 5 && !measured && Valley.Time < edgeDeadline; attempt++)
                    {
                        if (!host.Active)
                            yield return EnsureActiveBubble(game, host, edgeTried, edgeDeadline);
                        if (!host.Active) break;

                        Vector3 headStart = host.ActiveHeadWorld;
                        Vector3 backDirXZ = new Vector3(cam.transform.position.x - headStart.x, 0f, cam.transform.position.z - headStart.z);
                        if (backDirXZ.sqrMagnitude < 0.01f)
                            backDirXZ = new Vector3(-cam.transform.forward.x, 0f, -cam.transform.forward.z);
                        if (backDirXZ.sqrMagnitude < 0.01f)
                            backDirXZ = Vector3.back;
                        backDirXZ.Normalize();

                        int poseStartFrame = Time.frameCount;
                        float aspect = cam.aspect > 0.1f ? cam.aspect : (float)Screen.width / Mathf.Max(1, Screen.height);
                        Vector3 lastVp = default;
                        bool readyToMeasure = false;

                        // Hold the camera using Valley.Cam's real FOV so the speaker sits at ~6% or ~94%
                        // of the screen width, wait for LateHooks and the display to draw at that pose, then measure.
                        for (int f = 0; f < 10; f++)
                        {
                            if (!host.Active) break;
                            HoldCameraAtEdge(game, host.ActiveHeadWorld, backDirXZ, 3.8f, realFov, aspect, wantVpX);
                            yield return null;
                            if (!host.Active) break;

                            lastVp = cam.WorldToViewportPoint(host.ActiveHeadWorld);
                            bool freshDraw = host.LastDrawnFrame > poseStartFrame && host.LastDrawnFrame >= Time.frameCount - 2;
                            bool onTargetEdge = lastVp.z > 0.2f && (wantLeft ? (lastVp.x >= 0f && lastVp.x <= 0.18f) : (lastVp.x >= 0.82f && lastVp.x <= 1f));
                            if (f >= 2 && freshDraw && onTargetEdge)
                            {
                                readyToMeasure = true;
                                break;
                            }
                        }

                        // Only measure a bubble drawn after the held camera took effect; if the line ended first, retry.
                        bool hasFreshDraw = host.Active && host.LastDrawnFrame > poseStartFrame && host.LastDrawnFrame >= Time.frameCount - 2;
                        if (readyToMeasure || hasFreshDraw)
                        {
                            testedEdges++;
                            lastVp = cam.WorldToViewportPoint(host.ActiveHeadWorld);
                            if (wantLeft) leftVpX = lastVp.x; else rightVpX = lastVp.x;
                            if (lastVp.z > 0.2f && (wantLeft ? (lastVp.x >= 0f && lastVp.x <= 0.18f) : (lastVp.x >= 0.82f && lastVp.x <= 1f)))
                                nearEdgeConfirmed++;
                            Rect r = host.LastDrawnRect;
                            float W = host.LastCanvasW, H = host.LastCanvasH;
                            float outAmt = Mathf.Max(0f, -r.xMin, -r.yMin, r.xMax - W, r.yMax - H);
                            if (outAmt > worstOut) worstOut = outAmt;
                            if (outAmt > 0.5f) edgeViolations++;
                            if (host.LastOverlappedHud) hudOverlaps++;
                            measured = true;
                        }
                        else
                        {
                            game.ReleaseCamera();
                            yield return null;
                        }
                    }
                }

                game.ReleaseCamera();
                edgeOk = testedEdges == 2 && nearEdgeConfirmed == 2 && edgeViolations == 0 && hudOverlaps == 0;
                edgeInfo = "tested=" + testedEdges + " nearEdge=" + nearEdgeConfirmed
                    + " out=" + worstOut.ToString("F1") + " violations=" + edgeViolations
                    + " hudOverlap=" + hudOverlaps
                    + " vpX=" + leftVpX.ToString("F2") + "/" + rightVpX.ToString("F2");
            }
            Check(edgeOk, "bubble stays inside screen at edge", edgeInfo);

            // 6. Two people never speak at once in 60 seconds (+ night screenshot).
            Valley.RequestHour(21.5f, true);
            Valley.RequestWeather(0, true);
            game.Talk16ProbeStand(downtown, 0f);
            yield return Settle(game, 35);
            host.ResetState();

            float watchStart = Valley.Time;
            int maxSimultaneous = 0;
            int illegalInterrupts = 0;
            int spokenBeforeWatch = host.TotalSpoken;
            int prevSpeakerId = -1;
            float prevElapsed = 0f;
            bool nightShotTaken = false;
            Talk16FolkInfo nightFolk = default;
            bool hasNightFolk = false;

            while (Valley.Time - watchStart < 60f)
            {
                if (!host.Active)
                {
                    if (!hasNightFolk || !game.Talk16ReadFolk(nightFolk.slot, out nightFolk)
                        || (nightFolk.map - game.Talk16Player).sqrMagnitude > 6.5f * 6.5f)
                    {
                        if (FindNearbyFolk(game, host, true, false, out nightFolk))
                        {
                            hasNightFolk = true;
                            PlaceBesideFolk(game, nightFolk, 3.6f);
                        }
                    }
                    else
                    {
                        game.Talk16ProbeAim(Heading(nightFolk.map - game.Talk16Player));
                    }
                }
                else
                {
                    if (host.ActiveSpeakerCount > maxSimultaneous) maxSimultaneous = host.ActiveSpeakerCount;
                    if (prevSpeakerId > 0 && host.ActiveSpeakerId != prevSpeakerId && prevElapsed < 1.95f)
                        illegalInterrupts++;
                    prevSpeakerId = host.ActiveSpeakerId;
                    prevElapsed = host.ActiveElapsed;

                    if (!nightShotTaken && host.ActiveCategory == Talk16Category.Night
                        && host.ActiveAlpha >= 0.95f && host.LastDrawnFrame >= Time.frameCount - 2)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, "talk16-night.png"));
                        nightShotTaken = true;
                        for (int f = 0; f < 3; f++) yield return null;
                    }
                }
                if (!host.Active) { prevSpeakerId = -1; prevElapsed = 0f; }
                yield return null;
            }
            int spokenInWatch = host.TotalSpoken - spokenBeforeWatch;
            Check(maxSimultaneous <= 1 && illegalInterrupts == 0 && spokenInWatch >= 1,
                "two people never speak at once in 60 seconds",
                "maxSim=" + maxSimultaneous + " illegalInterrupts=" + illegalInterrupts + " spoken=" + spokenInWatch);
            Check(nightShotTaken, "night bubble screenshot captured", "nightShot=" + nightShotTaken + " night=" + Valley.Night.ToString("F2"));

            // 7. Nothing is said while paused (even with an eligible person right in front and zero cooldown).
            float endActiveWait = Valley.Time;
            while (host.Active && Valley.Time - endActiveWait < 6f) yield return null;
            if (FindNearbyFolk(game, host, true, false, out var pauseFolk))
                PlaceBesideFolk(game, pauseFolk, 2.8f);
            yield return null;
            game.Talk16ProbeSetPage(3); // Pause menu
            yield return null;
            yield return null;
            host.PrimeOrdinaryForPauseTest();
            int spokenAtPause = host.TotalSpoken;
            int drawnAtPause = host.LastDrawnFrame;
            float pauseRealStart = Time.unscaledTime;
            bool sawPaused = false;
            while (Time.unscaledTime - pauseRealStart < 3.5f)
            {
                if (Valley.Paused) sawPaused = true;
                yield return null;
            }
            bool quietWhilePaused = sawPaused && host.TotalSpoken == spokenAtPause && host.LastDrawnFrame == drawnAtPause;
            game.Talk16ProbeSetPage(0);
            float resumeWait = Valley.Time;
            while (Valley.Time - resumeWait < 2.0f && host.TotalSpoken == spokenAtPause) yield return null;
            bool spokeAfterResume = host.TotalSpoken > spokenAtPause;
            Check(quietWhilePaused && spokeAfterResume, "nothing is said while paused",
                "paused=" + sawPaused + " spokenDelta=" + (host.TotalSpoken - spokenAtPause) + " drawnDelta=" + (host.LastDrawnFrame - drawnAtPause) + " resumed=" + spokeAfterResume);

            // Allow pending screenshots to flush before quitting.
            for (int f = 0; f < 5; f++) yield return null;
            Debug.Log("AMHERST talk16 probe finished, " + talk16Fails + " failed");
            Application.Quit(talk16Fails == 0 ? 0 : 3);
        }
    }
}
#endif
