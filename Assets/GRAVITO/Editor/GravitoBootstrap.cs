using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravito.EditorTools
{
    /// <summary>
    /// Editor bootstrap: generates SandboxScene / Stage01-03 from StageLibrary, registers them in
    /// Build Settings and applies portrait player settings. Runs automatically once when the
    /// project opens without the scenes; can be re-run from the GRAVITO menu.
    /// </summary>
    [InitializeOnLoad]
    public static class GravitoBootstrap
    {
        private const string Root = "Assets/GRAVITO";
        private const string SceneDir = "Assets/GRAVITO/Scenes";
        private const string SessionKey = "GRAVITO.BootstrapChecked";

        static GravitoBootstrap()
        {
            EditorApplication.delayCall += AutoRun;
        }

        private static string ScenePath(StageDefinition def)
        {
            return SceneDir + "/" + def.id + ".unity";
        }

        private static void AutoRun()
        {
            if (SessionState.GetBool(SessionKey, false))
            {
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += AutoRun; // try again when the editor is idle
                return;
            }
            SessionState.SetBool(SessionKey, true);

            if (!File.Exists(SceneDir + "/" + StageLibrary.SandboxId + ".unity"))
            {
                Debug.Log("[GRAVITO] Scenes not found. Creating SandboxScene and Stage01-03...");
                BuildAll(true);
            }
        }

        [MenuItem("GRAVITO/Bootstrap (Create All Scenes)", false, 0)]
        private static void BootstrapMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            BuildAll(true);
        }

        [MenuItem("GRAVITO/Open SandboxScene", false, 20)]
        private static void OpenSandbox()
        {
            OpenStage(StageLibrary.SandboxId);
        }

        [MenuItem("GRAVITO/Open Stage01", false, 21)]
        private static void OpenStage01() { OpenStage("Stage01"); }

        [MenuItem("GRAVITO/Open Stage02", false, 22)]
        private static void OpenStage02() { OpenStage("Stage02"); }

        [MenuItem("GRAVITO/Open Stage03", false, 23)]
        private static void OpenStage03() { OpenStage("Stage03"); }

        [MenuItem("GRAVITO/Play SandboxScene", false, 40)]
        private static void PlaySandbox()
        {
            OpenStage(StageLibrary.SandboxId);
            EditorApplication.EnterPlaymode();
        }

        private static void OpenStage(string id)
        {
            string path = SceneDir + "/" + id + ".unity";
            if (!File.Exists(path))
            {
                BuildAll(false);
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
        }

        public static void BuildAll(bool openSandbox)
        {
            EnsureFolder("Assets", "GRAVITO");
            EnsureFolder(Root, "Scenes");
            ConfigurePlayer();

            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();
            foreach (StageDefinition def in StageLibrary.All())
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                GravitoSceneBuilder.Build(def);
                string path = ScenePath(def);
                EditorSceneManager.SaveScene(scene, path);
                buildScenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (openSandbox)
            {
                EditorSceneManager.OpenScene(SceneDir + "/" + StageLibrary.SandboxId + ".unity", OpenSceneMode.Single);
            }
            Debug.Log("[GRAVITO] Bootstrap complete: " + buildScenes.Count + " scenes in " + SceneDir +
                      ". Press Play (Game view: portrait, e.g. 1080x1920).");
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "GRAVITO";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            EnsureLegacyInput();
        }

        /// <summary>
        /// The project uses UnityEngine.Input and StandaloneInputModule. If Active Input Handling is
        /// "Input System Package (New)" only, switch it to "Both" (requires an editor restart).
        /// </summary>
        private static void EnsureLegacyInput()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0)
            {
                return;
            }
            SerializedObject so = new SerializedObject(assets[0]);
            SerializedProperty prop = so.FindProperty("activeInputHandler");
            if (prop != null && prop.intValue == 1)
            {
                prop.intValue = 2; // 0 = Input Manager (Old), 1 = Input System (New), 2 = Both
                so.ApplyModifiedProperties();
                Debug.LogWarning("[GRAVITO] Active Input Handling set to 'Both'. Restart the Unity Editor for it to take effect.");
            }
        }
    }
}
