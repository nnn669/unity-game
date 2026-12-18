using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 无 UI 的自动构建入口（供 GitHub Actions / GameCI 调用）：
/// 1. 程序化创建一个空场景 Main.unity 并加入 Build Settings；
/// 2. 应用 2D / WebGL 相关 PlayerSettings；
/// 3. 构建 WebGL 到 Builds/WebGL。
/// 调用方式：Unity -batchmode -executeMethod AutoBuild.BuildWebGL
/// </summary>
public static class AutoBuild
{
    public static void BuildWebGL()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        // ---------- 1. 场景 ----------
        string sceneDir = Path.Combine(projectRoot, "Assets", "Scenes");
        Directory.CreateDirectory(sceneDir);
        const string scenePath = "Assets/Scenes/Main.unity";

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        bool saved = EditorSceneManager.SaveScene(scene, scenePath);
        if (!saved)
        {
            Debug.LogError("[AutoBuild] 保存场景失败: " + scenePath);
            EditorApplication.Exit(1);
            return;
        }
        AssetDatabase.Refresh();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(scenePath, true)
        };
        AssetDatabase.SaveAssets();

        // ---------- 2. 项目设置 ----------
        PlayerSettings.companyName = "nnn669";
        PlayerSettings.productName = "Coin Catcher";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.defaultScreenWidth = 960;
        PlayerSettings.defaultScreenHeight = 600;
        PlayerSettings.runInBackground = true;

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.WebGL.dataCaching = true;

        // ---------- 3. 切换平台并构建 ----------
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            if (!switched)
            {
                Debug.LogError("[AutoBuild] 切换 WebGL 平台失败（缺少 WebGL Build Support 模块）");
                EditorApplication.Exit(1);
                return;
            }
        }

        string outputDir = Path.Combine(projectRoot, "Builds", "WebGL");
        if (Directory.Exists(outputDir))
        {
            Directory.Delete(outputDir, true);
        }
        Directory.CreateDirectory(outputDir);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = outputDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        Debug.Log("[AutoBuild] result=" + summary.result
                  + " errors=" + summary.totalErrors
                  + " size=" + summary.totalSize
                  + " time=" + summary.totalTime);

        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("[AutoBuild] 构建失败: " + summary.result);
            EditorApplication.Exit(1);
            return;
        }

        string indexPath = Path.Combine(outputDir, "index.html");
        if (!File.Exists(indexPath))
        {
            Debug.LogError("[AutoBuild] 构建完成但缺少 index.html: " + indexPath);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[AutoBuild] 构建成功: " + outputDir);
    }
}
