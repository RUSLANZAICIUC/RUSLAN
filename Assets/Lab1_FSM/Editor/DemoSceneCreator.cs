using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lab1.FSM.EditorTools
{
    /// <summary>
    /// Автоматически создаёт демо-сцену Assets/Lab1_FSM/Scenes/FSM_Demo.unity
    /// и добавляет меню Lab1 FSM в Unity Editor.
    /// </summary>
    [InitializeOnLoad]
    public static class DemoSceneCreator
    {
        public const string SceneFolder = "Assets/Lab1_FSM/Scenes";
        public const string ScenePath = SceneFolder + "/FSM_Demo.unity";

        static DemoSceneCreator()
        {
            EditorApplication.delayCall += AutoCreate;
        }

        static void AutoCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath)) return;
            CreateScene();
        }

        [MenuItem("Lab1 FSM/Открыть демо-сцену", priority = 0)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Lab1 FSM/Пересоздать демо-сцену", priority = 1)]
        public static void RecreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Populate(scene);
            Directory.CreateDirectory(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
        }

        public static void CreateScene()
        {
            try
            {
                Directory.CreateDirectory(SceneFolder);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                Populate(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorSceneManager.CloseScene(scene, true);
                AddToBuildSettings();
                AssetDatabase.Refresh();
                Debug.Log($"[Lab1 FSM] Создана демо-сцена {ScenePath}. Откройте её (Lab1 FSM -> Открыть демо-сцену) и нажмите Play.");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Lab1 FSM] Не удалось автоматически создать сцену: " + e.Message +
                                 "\nИспользуйте меню Lab1 FSM -> Пересоздать демо-сцену.");
            }
        }

        static void Populate(Scene scene)
        {
            var go = new GameObject("LevelBuilder (Cyber Arena)");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<LevelBuilder>();
        }

        static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == ScenePath)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
