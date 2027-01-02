using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatchUp
{
    internal static class ScavengingSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/ScavengingPrototype.unity";

        [MenuItem("Tools/CatchUp/Create Scavenging Prototype Scene")]
        private static void CreateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null || File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(9.6f, 19.4f, -10f);
            camera.GetComponent<Camera>().orthographic = true;
            new GameObject("Scavenging Prototype").AddComponent<ScavengingSceneBootstrap>();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.LogError($"Could not save {ScenePath}.");
        }
    }
}
