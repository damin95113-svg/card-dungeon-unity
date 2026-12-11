using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildTools
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    [MenuItem("Card Dungeon/Make scene")]
    public static void MakeScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        if (!File.Exists(ScenePath))
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(sc, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        // Room3D uses Shader.Find("Standard"); make sure it ships in builds.
        var gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        var so = new SerializedObject(gs); var arr = so.FindProperty("m_AlwaysIncludedShaders");
        foreach (var name in new[] { "Standard", "Sprites/Default", "CardDungeon/FloorTile", "CardDungeon/Toon", "CardDungeon/ToonOutline", "CardDungeon/ToonFloorTile", "CardDungeon/Billboard", "Hidden/CardDungeon/Post" })
        {
            var sh = Shader.Find(name); bool has = false;
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) has = true;
            if (!has && sh) { arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh; }
        }
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }
    [MenuItem("Card Dungeon/Build Windows")]
    public static void BuildWin()
    {
        MakeScene();
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true; // test runs keep going when the window loses focus
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Build/CardDungeon.exe", target = BuildTarget.StandaloneWindows64 });
        Debug.Log("BUILD RESULT " + r.summary.result + " errors=" + r.summary.totalErrors);
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
