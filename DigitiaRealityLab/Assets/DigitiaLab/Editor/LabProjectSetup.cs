using System.Collections.Generic;
using System.IO;
using Digitia.Lab.Scene;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Digitia.Lab.Editor
{
    /// <summary>
    /// One-click (and first-open automatic) project setup:
    ///  • creates and assigns a URP pipeline asset if the project has none,
    ///  • builds the Experiment 001 scene with <see cref="LabSceneFactory"/>, saves generated
    ///    materials/textures as assets, registers the scene in Build Settings and opens it.
    /// </summary>
    [InitializeOnLoad]
    public static class LabProjectSetup
    {
        public const string Root = "Assets/DigitiaLab";
        public const string ScenePath = Root + "/Scenes/Experiment001_PhysicsLab.unity";
        const string SettingsFolder = Root + "/Settings";
        const string GeneratedFolder = Root + "/Generated";
        const string PipelinePath = SettingsFolder + "/DigitiaLab_URP.asset";
        const string RendererPath = SettingsFolder + "/DigitiaLab_URP_Renderer.asset";
        const string AutoSetupKey = "DigitiaLab.AutoSetupDone";

        static LabProjectSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
            if (SessionState.GetBool(AutoSetupKey, false)) return;
            SessionState.SetBool(AutoSetupKey, true);

            EnsureUniversalRenderPipeline();
            if (!File.Exists(ScenePath))
            {
                Debug.Log("[DigitiaLab] First open: building the Experiment 001 scene.");
                BuildScene(promptToSave: false);
            }
        }

        [MenuItem("Digitia Lab/Build Experiment 001 Scene", priority = 0)]
        public static void BuildSceneMenu() => BuildScene(promptToSave: true);

        [MenuItem("Digitia Lab/Open Experiment 001 Scene", priority = 1)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { BuildScene(promptToSave: true); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        /// <summary>Entry point for command-line builds: -executeMethod Digitia.Lab.Editor.LabProjectSetup.BuildSceneBatch</summary>
        public static void BuildSceneBatch() => BuildScene(promptToSave: false);

        [MenuItem("Digitia Lab/Configure URP", priority = 20)]
        public static void ConfigureUrpMenu()
        {
            Debug.Log(EnsureUniversalRenderPipeline()
                ? "[DigitiaLab] URP pipeline asset created and assigned."
                : "[DigitiaLab] URP already configured.");
        }

        [MenuItem("Digitia Lab/Show Telemetry Folder", priority = 40)]
        public static void ShowTelemetryFolder()
        {
            var folder = Path.Combine(Application.persistentDataPath, "Telemetry");
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        /// <summary>Builds, saves and opens the laboratory scene. Returns the saved scene path.</summary>
        public static string BuildScene(bool promptToSave)
        {
            if (promptToSave && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return null;

            EnsureUniversalRenderPipeline();
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(GeneratedFolder);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lit = LoadOrCreateMaterial(GeneratedFolder + "/Lab_LitTemplate.mat", LabMaterials.FindLitShader(), Color.white);
            var line = LoadOrCreateMaterial(GeneratedFolder + "/Lab_Line.mat", LabMaterials.FindLineShader(), Color.white);
            var grid = LoadOrCreateGridTexture(GeneratedFolder + "/Lab_Grid.asset");

            var handles = LabSceneFactory.Build(new LabSceneOptions
            {
                litTemplate = lit,
                lineMaterial = line,
                gridTexture = grid,
            });

            ConfigureLighting(handles);
            PersistGeneratedObjects(scene);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DigitiaLab] Experiment 001 scene saved to {ScenePath}. Press Play to start.");
            return ScenePath;
        }

        /// <summary>Makes sure a Universal Render Pipeline asset is active. Returns true if anything changed.</summary>
        public static bool EnsureUniversalRenderPipeline()
        {
            bool changed = false;
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
            {
                var asset = FindOrCreatePipelineAsset();
                GraphicsSettings.defaultRenderPipeline = asset;
                changed = true;
            }

            // Quality levels may override the default pipeline; make sure none points elsewhere.
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                var levelAsset = QualitySettings.GetRenderPipelineAssetAt(i);
                if (levelAsset != null && !(levelAsset is UniversalRenderPipelineAsset))
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = null;
                    changed = true;
                }
            }
            QualitySettings.SetQualityLevel(current, false);

            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                PlayerSettings.colorSpace = ColorSpace.Linear;
                changed = true;
            }
            if (changed) AssetDatabase.SaveAssets();
            return changed;
        }

        static UniversalRenderPipelineAsset FindOrCreatePipelineAsset()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (existing != null) return existing;
            }

            EnsureFolder(SettingsFolder);
            var asset = UniversalRenderPipelineAsset.Create();
            // Creates "Assets/UniversalRenderer.asset" with default post-processing data and assigns it.
            const string builtinRendererPath = "Assets/UniversalRenderer.asset";
            bool rendererPathTaken = File.Exists(builtinRendererPath);
            if (!rendererPathTaken)
            {
                asset.LoadBuiltinRendererData();
                AssetDatabase.MoveAsset(builtinRendererPath, RendererPath);
            }
            else
            {
                Debug.LogWarning("[DigitiaLab] Assets/UniversalRenderer.asset already exists; using a default renderer instead.");
                var data = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(data, RendererPath);
                asset = UniversalRenderPipelineAsset.Create(data);
            }

            asset.supportsHDR = true;
            asset.msaaSampleCount = 4;
            asset.shadowDistance = 60f;
            AssetDatabase.CreateAsset(asset, PipelinePath);
            AssetDatabase.SaveAssets();
            return asset;
        }

        static void ConfigureLighting(LabSceneHandles h)
        {
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.60f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.40f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.18f, 0.20f);
            if (h.sun != null) RenderSettings.sun = h.sun.GetComponent<Light>();
        }

        /// <summary>Saves runtime-created materials/textures referenced by the scene as assets.</summary>
        static void PersistGeneratedObjects(UnityEngine.SceneManagement.Scene scene)
        {
            var saved = new HashSet<Object>();
            var used = new HashSet<string>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    foreach (var m in mats)
                    {
                        if (m == null || saved.Contains(m) || EditorUtility.IsPersistent(m)) continue;
                        if (m.mainTexture != null && !EditorUtility.IsPersistent(m.mainTexture))
                            AssetDatabase.CreateAsset(m.mainTexture, UniquePath("Tex_" + m.mainTexture.name, ".asset", used));
                        AssetDatabase.CreateAsset(m, UniquePath("Mat_" + m.name, ".mat", used));
                        saved.Add(m);
                    }
                }
            }
        }

        static string UniquePath(string baseName, string extension, HashSet<string> used)
        {
            EnsureFolder(GeneratedFolder + "/Scene");
            foreach (var c in Path.GetInvalidFileNameChars()) baseName = baseName.Replace(c, '_');
            string path = $"{GeneratedFolder}/Scene/{baseName}{extension}";
            int i = 2;
            while (used.Contains(path)) path = $"{GeneratedFolder}/Scene/{baseName}_{i++}{extension}";
            used.Add(path);
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path); // rebuilds overwrite previous output
            return path;
        }

        static Material LoadOrCreateMaterial(string path, Shader shader, Color color)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            LabMaterials.SetColor(m, color);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Texture2D LoadOrCreateGridTexture(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t != null) return t;
            t = LabMaterials.CreateGridTexture();
            AssetDatabase.CreateAsset(t, path);
            return t;
        }

        static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
