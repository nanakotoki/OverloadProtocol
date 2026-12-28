using System;
using Overload.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Overload.Editor
{
    public static class DataValidatorMenu
    {
        public const string Main = "Assets/Scenes/Main.unity";

        [MenuItem("Overload/Validate Data")]
        public static void Validate()
        {
            var data = ConfigLoader.Load();
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Main))
                throw new InvalidOperationException("Missing " + Main);
            var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
            if (scenes.Length != 1) throw new InvalidOperationException("Expected exactly one scene");
            Debug.Log($"[M9] Data OK: {data.Items.Length} tactical items, {data.Pilots.Length} pilots, {data.Meta.tech.Length} upgrades, {data.Meta.achievements.Length} achievements, {data.Weapons.Length} weapons, {data.Enemies.Length} enemies, {data.Sets.Length} sets, {data.Waves.Length} waves, {data.Modules.Length} modules, {data.Protocols.Length} protocols");
        }

        // Run from a clean batch session. Keep the original scene GUID and contents.
        public static void Prepare()
        {
            const string sample = "Assets/Scenes/SampleScene.unity";
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Main))
            {
                string error = AssetDatabase.MoveAsset(sample, Main);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }
            var scene = EditorSceneManager.OpenScene(Main);
            var roots = scene.GetRootGameObjects();
            if (roots.Length != 1 || roots[0].name != "Main Camera" || !roots[0].GetComponent<Camera>()
                || roots[0].transform.childCount != 0)
                throw new InvalidOperationException("Main must contain only the default Main Camera");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Main, true) };
            Validate();
            AssetDatabase.SaveAssets();
        }
    }
}
