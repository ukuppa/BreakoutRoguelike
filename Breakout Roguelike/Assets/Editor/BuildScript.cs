using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("BuildScript: No enabled scenes found in EditorBuildSettings!");
            EditorApplication.Exit(1);
            return;
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string buildFolder = Path.Combine(projectRoot, "Builds", "Windows");
        string exePath = Path.Combine(buildFolder, "RogueBreaker.exe");

        Directory.CreateDirectory(buildFolder);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"BuildScript: Windows build SUCCEEDED ({summary.totalSize / (1024f * 1024f):0.0} MB) -> {exePath}");
            EditorApplication.Exit(0);
        }
        else
        {
            Debug.LogError($"BuildScript: Windows build FAILED ({summary.result}, errors: {summary.totalErrors})");
            EditorApplication.Exit(1);
        }
    }
}
