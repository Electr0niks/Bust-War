#if UNITY_EDITOR || DEBUG
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BustWars.Core.Building;
using BustWars.Core.Inventory;
using BustWars.Core.Match;
using BustWars.Game.Building;
using BustWars.Game.Match;
using BustWars.Game.Network;
using BustWars.Game.Player;
using BustWars.Game.Settings;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BustWars.Game.DebugTools
{
    /// <summary>
    /// M6 step 6: measures the busiest match (docs/QUALITY.md, section 3) in a development build, host side.
    /// "-bwhost -bwbench 6": waits for 6 players, launches a 3v3, builds 150 pieces per team, drops 50 crates,
    /// then writes the timings of every case in perf.txt (persistent data folder) and quits. See tools/perf.ps1.
    /// </summary>
    public sealed class PerfBench : MonoBehaviour
    {
        private const float WarmUpSec = 1.5f, MeasureSec = 5f;

        private int _players;
        private readonly StringBuilder _report = new StringBuilder();
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private ProfilerRecorder _main, _render, _gc, _batches, _setPass, _triangles, _physics;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateIfAsked()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-bwbench");
            if (at < 0) return;
            var bench = new GameObject("PerfBench").AddComponent<PerfBench>();
            DontDestroyOnLoad(bench.gameObject);
            bench._players = at + 1 < args.Length && int.TryParse(args[at + 1], out int n) ? n : 1;
        }

        private IEnumerator Start()
        {
            _main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Main Thread Frame Time");
            _render = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Render Thread Frame Time");
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            _physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Simulate");
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            float started = Time.realtimeSinceStartup;
            _report.AppendLine($"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | scene ready after {started:0.0} s");

            while (MatchDirector.Current == null || !MatchDirector.Current.InLobby || MatchDirector.Players().Count < _players) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            MatchDirector director = MatchDirector.Current;
            director.AuthoritySetTeamSize(3);
            foreach (NetworkPlayer p in MatchDirector.Players()) p.AuthoritySetReady(true);
            director.AuthorityLaunch();
            _report.AppendLine($"players {MatchDirector.Players().Count}, launched {!director.InLobby}");
            yield return new WaitForSecondsRealtime(2f);
            yield return Case("prep, empty map");
            director.AuthoritySkipPhase();
            BuildForts();
            yield return Case("300 pieces");
            yield return Case("300 pieces, crates falling", crates: true);
            while (director.Clock.Phase != MatchPhase.SuddenDeath) { director.AuthoritySkipPhase(); yield return null; }
            yield return new WaitForSecondsRealtime(7f); // the storm and its music come in
            yield return Case("storm, crates falling", crates: true);

            int quality = SettingsStore.Current.graphicsQuality;
            for (int q = 0; q < 3; q++)
            {
                SetQuality(q);
                yield return Case("storm, quality " + q);
            }
            SetQuality(1);
            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urp)
            {
                foreach (ScriptableRendererFeature f in Features(urp))
                {
                    if (f == null || !f.isActive) continue;
                    f.SetActive(false);
                    yield return Case("storm, without " + f.name);
                    f.SetActive(true);
                }
                float shadows = urp.shadowDistance;
                urp.shadowDistance = 0f;
                yield return Case("storm, without shadows");
                urp.shadowDistance = shadows;
            }
            UniversalAdditionalCameraData cam = Camera.main != null ? Camera.main.GetUniversalAdditionalCameraData() : null;
            if (cam != null)
            {
                cam.renderPostProcessing = false;
                yield return Case("storm, without post-processing");
                cam.renderPostProcessing = true;
            }
            SetQuality(quality);
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "perf.txt"), _report.ToString());
            Application.Quit();
        }

        private static List<ScriptableRendererFeature> Features(UniversalRenderPipelineAsset urp)
        {
            var features = new List<ScriptableRendererFeature>();
            foreach (ScriptableRendererData data in urp.rendererDataList) if (data != null) features.AddRange(data.rendererFeatures);
            return features;
        }

        // In memory only: the player's own choice is put back at the end.
        private static void SetQuality(int level)
        {
            SettingsStore.Current.graphicsQuality = level;
            FindAnyObjectByType<SettingsApplier>().SendMessage("Apply");
        }

        private IEnumerator Case(string title, bool crates = false)
        {
            // From the gate of the base, the whole map ahead.
            var motor = LocalPlayer.Root.GetComponent<PlayerMotor>();
            float side = motor.Team == Team.Blue ? -1f : 1f;
            motor.Teleport(new Vector3(side * 56f, 0.05f, 7f), Quaternion.Euler(0f, -side * 90f, 0f));
            LocalPlayer.Root.GetComponent<PlayerLook>().Face(-side * 90f);
            if (crates) DropCrates();
            yield return new WaitForSecondsRealtime(crates ? 0.3f : WarmUpSec);

            int frames = 0, gcFrames = 0;
            double main = 0, render = 0, gpu = 0, gc = 0, physics = 0;
            long batches = 0, setPass = 0, triangles = 0;
            var times = new List<float>(8192);
            float until = Time.realtimeSinceStartup + MeasureSec;
            while (Time.realtimeSinceStartup < until)
            {
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if (FrameTimingManager.GetLatestTimings(1, _timing) > 0) gpu += _timing[0].gpuFrameTime;
                frames++;
                times.Add(Time.unscaledDeltaTime * 1000f);
                main += _main.LastValue * 1e-6;
                render += _render.LastValue * 1e-6;
                physics += _physics.LastValue * 1e-6;
                gc += _gc.LastValue;
                if (_gc.LastValue > 0) gcFrames++;
                batches += _batches.LastValue;
                setPass += _setPass.LastValue;
                triangles += _triangles.LastValue;
            }
            times.Sort();
            float total = 0f;
            foreach (float t in times) total += t;
            _report.AppendLine($"{title,-38} fps {1000f * frames / total,5:0} | worst 1% {times[(int)(times.Count * 0.99f)],5:0.0} ms, max {times[times.Count - 1],5:0.0} ms | " +
                $"main {main / frames,5:0.00} render {render / frames,5:0.00} gpu {gpu / frames,5:0.00} physics {physics / frames,5:0.00} ms | " +
                $"GC {gc / frames,6:0} B/frame in {100f * gcFrames / frames:0}% | batches {batches / frames} setpass {setPass / frames} tris {triangles / frames / 1000}k");
        }

        // 150 pieces per team, spread over the islands like real forts.
        private static void BuildForts()
        {
            string[] ids = { ItemIds.StoneWall, ItemIds.Plank, ItemIds.Platform, ItemIds.Ramp, ItemIds.TeamDoor, ItemIds.Trampoline, ItemIds.SlipperyFloor, ItemIds.Fan };
            for (int t = 0; t < 2; t++)
                for (int i = 0; i < 150; i++)
                {
                    string id = ids[i % ids.Length];
                    if (!LocalPlayer.Holder.Catalog.TryGet(id, out var entry) || entry.structure == null) continue;
                    float x = 34f + (i % 10) * 2.5f, z = -13f + (i / 10 % 5) * 6f;
                    var at = new Vector3(t == 0 ? -x : x, (i / 50) * 2.6f, z);
                    Structure piece = Net.Spawn(entry.structure, at, Quaternion.Euler(0f, i % 4 * 90f, 0f));
                    piece.AuthoritySetTeam(t == 0 ? Team.Blue : Team.Orange);
                }
        }

        private static void DropCrates()
        {
            foreach (var old in new List<Inventory.WorldItem>(Inventory.WorldItem.Active))
                if (old.name.StartsWith("Item_" + ItemIds.Crate)) Net.Despawn(old.gameObject);
            for (int i = 0; i < 50; i++)
                LocalPlayer.Holder.Spawn(ItemIds.Crate, new Vector3((i % 7 - 3) * 1.1f, 12f + i % 3 * 1.2f, (i / 7 - 3) * 1.1f), Quaternion.Euler(0f, i * 17f, 0f));
        }

        private void OnDestroy()
        {
            _main.Dispose();
            _render.Dispose();
            _gc.Dispose();
            _batches.Dispose();
            _setPass.Dispose();
            _triangles.Dispose();
            _physics.Dispose();
        }
    }
}
#endif
