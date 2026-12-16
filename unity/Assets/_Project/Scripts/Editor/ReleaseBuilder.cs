using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>
    /// M6: the build to send to Steam (docs/STEAM.md): only the arena, no development tools, and a folder ready to
    /// upload: files that must not ship are removed, licenses are added.
    /// </summary>
    [NoAutoStaticsCleanup] // constant lists
    public static class ReleaseBuilder
    {
        private const string Folder = "Builds/Release";
        private const string Scene = "Assets/_Project/Scenes/Arena_Greybox.unity";

        // Debug symbols and tools. steam_appid.txt is never copied either: Steam itself tells the game its App ID.
        private static readonly string[] NotShipped =
        {
            "*_BackUpThisFolder_ButDontShipItWithYourGame", "*_DoNotShip", "WinPixEventRuntime.dll", "FishNet.SDK.Id", "steam_appid.txt"
        };

        private static readonly (string from, string to)[] Licenses =
        {
            ("Assets/ThirdParty/FishySteamworks/LICENSE.txt", "FishySteamworks.txt"),
            ("Assets/_Project/Audio/LICENSE_Kenney.txt", "Kenney.txt"),
            ("Assets/_Project/Art/Fonts/LICENSE_LilitaOne.txt", "LilitaOne.txt"),
            ("Packages/com.rlabrecque.steamworks.net/LICENSE.md", "Steamworks.NET.txt")
        };

        [MenuItem("Bust Wars/Build Release")]
        public static void BuildFromMenu() => Debug.Log(Build());

        /// <summary>Builds, cleans the folder and says what came out.</summary>
        public static string Build()
        {
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true); // no file left from an older version
            CoreBuildData.instance.Dispose(); // Play mode can leave a list holding SettingsApplier's destroyed copy
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = Folder + "/BustWars.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result == BuildResult.Succeeded)
            {
                RemoveNotShipped();
                CopyLicenses();
            }
            return $"result={report.summary.result} errors={report.summary.totalErrors} warnings={report.summary.totalWarnings} " +
                $"size={FolderMB()}MB time={report.summary.totalTime.TotalSeconds:F0}s version={PlayerSettings.bundleVersion}";
        }

        private static void RemoveNotShipped()
        {
            foreach (string pattern in NotShipped)
            {
                foreach (string dir in Directory.GetDirectories(Folder, pattern)) Directory.Delete(dir, true);
                foreach (string file in Directory.GetFiles(Folder, pattern)) File.Delete(file);
            }
        }

        private static void CopyLicenses()
        {
            string to = Path.Combine(Folder, "Licenses");
            Directory.CreateDirectory(to);
            foreach ((string from, string name) in Licenses) File.Copy(Path.GetFullPath(from), Path.Combine(to, name), true);
        }

        private static long FolderMB()
        {
            long bytes = 0;
            foreach (string file in Directory.GetFiles(Folder, "*", SearchOption.AllDirectories)) bytes += new FileInfo(file).Length;
            return bytes / (1024 * 1024);
        }
    }
}
