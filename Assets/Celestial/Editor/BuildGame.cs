using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Celestial.EditorTools
{
    public static class BuildGame
    {
        const string StartScene = "Assets/Celestial/Scenes/Celestial.unity";

        [MenuItem("Celestial/Build/Android APK")]
        public static void Android()
        {
            bool previous = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                Build(BuildTarget.Android,"Android/Celestial.apk");
            }
            finally { EditorUserBuildSettings.buildAppBundle = previous; }
        }

        [MenuItem("Celestial/Build/iOS Xcode project")]
        public static void IOS() => Build(BuildTarget.iOS,"iOS");

        [MenuItem("Celestial/Build/Windows preview")]
        public static void Preview() => Build(BuildTarget.StandaloneWindows64,"Windows/Celestial.exe");

        static void Build(BuildTarget target, string output)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target),target))
                throw new InvalidOperationException("Install the Unity build module for " + target + " first.");
            string path=Path.GetFullPath(Path.Combine("Builds",output));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[] {StartScene}, locationPathName=path, target=target, options=BuildOptions.None
            });
            if (report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException(report.summary.result.ToString());
            Debug.Log($"Celestial {target} built at {path} ({report.summary.totalSize:N0} bytes)");
        }
    }
}
