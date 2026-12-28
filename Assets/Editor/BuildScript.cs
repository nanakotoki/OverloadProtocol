using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Overload.Editor
{
    public static class BuildScript
    {
        const string Windows = "Builds/Windows";
        const string Version = "1.0";
        public static void BuildWindows() => Build(Windows);
        public static void SmokeBuild() => Build("Logs/QA/Player");

        public static void BuildRelease()
        {
            BuildWindows();
            const string zip = "OverloadProtocol_v" + Version + "_Win64.zip";
            string temp = zip + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var archive = ZipFile.Open(temp, ZipArchiveMode.Create, Encoding.UTF8))
                {
                    // Ship only player files. Unity also writes debug symbols beside the player.
                    foreach (var name in new[] { "OverloadProtocol.exe", "UnityPlayer.dll",
                        "UnityCrashHandler64.exe", "NotoSansSC-OFL.txt", "操作说明.txt" })
                        archive.CreateEntryFromFile(Path.Combine(Windows, name), name);
                    foreach (var folder in new[] { "OverloadProtocol_Data", "MonoBleedingEdge" })
                    {
                        foreach (var path in Directory.EnumerateFiles(Path.Combine(Windows, folder),
                            "*", SearchOption.AllDirectories))
                        {
                            var name = path.Substring(Windows.Length + 1).Replace('\\', '/');
                            if (name.Contains("DoNotShip") || name.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase))
                                continue;
                            archive.CreateEntryFromFile(path, name);
                        }
                    }
                }
                if (File.Exists(zip)) File.Replace(temp, zip, null);
                else File.Move(temp, zip);
                Debug.Log("[M7] Packaged " + Path.GetFullPath(zip));
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        static void Build(string directory)
        {
            PlayerSettings.productName = "OverloadProtocol";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            DataValidatorMenu.Prepare();
            Directory.CreateDirectory(directory);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { DataValidatorMenu.Main },
                locationPathName = directory+"/OverloadProtocol.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Windows build failed: " + report.summary.result);
            File.Copy("Assets/Resources/Fonts/OFL.txt", directory+"/NotoSansSC-OFL.txt", true);
            File.Copy("操作说明.txt", Path.Combine(directory, "操作说明.txt"), true);
            Debug.Log("[M7] Built " + report.summary.outputPath);
        }
    }
}
