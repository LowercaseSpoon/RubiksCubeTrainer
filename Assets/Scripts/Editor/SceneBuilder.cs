using System.IO;
using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;
using RubiksCubeTrainer.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.Editor
{
    /// <summary>
    /// Deterministically generates all URP materials, CubeVisualConfig, PanelSettings,
    /// and MainScene.unity. Idempotent across repeated batchmode runs.
    /// Zero hand-authored scene/prefab/material YAML.
    /// </summary>
    public static class SceneBuilder
    {
        public const string MaterialsDir = "Assets/Materials";
        public const string ConfigDir = "Assets/Config";
        public const string UiDir = "Assets/UI";
        public const string ScenesDir = "Assets/Scenes";

        public const string ConfigPath = ConfigDir + "/CubeVisualConfig.asset";
        public const string PanelSettingsPath = UiDir + "/PanelSettings.asset";
        public const string ThemeTssPath = "Assets/Resources/UnityDefaultRuntimeTheme.tss";
        public const string MainScenePath = ScenesDir + "/MainScene.unity";

        private static readonly Color[] BasePaletteColors =
        {
            new Color(0.98f, 0.85f, 0.12f, 1f), // Yellow (U)
            new Color(0.95f, 0.96f, 0.97f, 1f), // White (D)
            new Color(0.08f, 0.64f, 0.29f, 1f), // Green (F)
            new Color(0.08f, 0.34f, 0.82f, 1f), // Blue (B)
            new Color(0.98f, 0.45f, 0.08f, 1f), // Orange (R)
            new Color(0.82f, 0.12f, 0.15f, 1f)  // Red (L)
        };

        [MenuItem("RubiksCubeTrainer/Build Main Scene & Assets")]
        public static void BuildAll()
        {
            EnsureFolder("Assets", "Materials");
            EnsureFolder("Assets", "Config");
            EnsureFolder("Assets", "UI");
            EnsureFolder("Assets", "Scenes");

            ConfigureProjectSettingsForMobilePortrait();

            CubeVisualConfig config = CreateOrUpdateMaterialsAndConfig();
            PanelSettings panelSettings = CreateOrUpdatePanelSettings();
            BuildMainScene(config, panelSettings);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SceneBuilder] Built materials, CubeVisualConfig, PanelSettings, and MainScene successfully.");
        }

        private static void ConfigureProjectSettingsForMobilePortrait()
        {
            PlayerSettings.companyName = "RubiksCubeTrainer";
            PlayerSettings.productName = "RubiksCubeTrainer";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.rubikscubetrainer.app");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.rubikscubetrainer.app");
        }

        private static CubeVisualConfig CreateOrUpdateMaterialsAndConfig()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (litShader == null)
            {
                throw new System.InvalidOperationException("Missing shader: Universal Render Pipeline/Lit");
            }
            if (unlitShader == null)
            {
                throw new System.InvalidOperationException("Missing shader: Universal Render Pipeline/Unlit");
            }

            Material bodyMat = CreateOrUpdateMaterial(
                MaterialsDir + "/CubeBody.mat", litShader, new Color(0.06f, 0.06f, 0.07f, 1f), 0.25f, false, Color.black);

            Material arrowMat = CreateOrUpdateMaterial(
                MaterialsDir + "/ArrowUnlit.mat", unlitShader, new Color(1.0f, 0.80f, 0.14f, 1f), 0f, false, Color.black);
            if (arrowMat.HasProperty("_Cull"))
            {
                arrowMat.SetFloat("_Cull", 0f); // Double-sided so turn arrows stay visible from any orbit angle.
                EditorUtility.SetDirty(arrowMat);
            }

            var litMats = new Material[6];
            var dimMats = new Material[6];
            var focusMats = new Material[6];

            for (int i = 0; i < 6; i++)
            {
                var fc = (FaceColor)i;
                string name = CubeColorPalette.GetColorName(fc);
                Color baseCol = BasePaletteColors[i];

                litMats[i] = CreateOrUpdateMaterial(
                    $"{MaterialsDir}/Sticker_{name}_Lit.mat", litShader, baseCol, 0.45f, false, Color.black);

                Color dimCol = Color.Lerp(baseCol, new Color(0.18f, 0.19f, 0.22f, 1f), 0.72f);
                dimMats[i] = CreateOrUpdateMaterial(
                    $"{MaterialsDir}/Sticker_{name}_Dim.mat", litShader, dimCol, 0.15f, false, Color.black);

                Color emission = baseCol * 0.45f;
                focusMats[i] = CreateOrUpdateMaterial(
                    $"{MaterialsDir}/Sticker_{name}_Focus.mat", litShader, baseCol, 0.6f, true, emission);
            }

            CubeVisualConfig config = AssetDatabase.LoadAssetAtPath<CubeVisualConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<CubeVisualConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            config.BodyMaterial = bodyMat;
            config.ArrowMaterial = arrowMat;
            config.LitStickers = litMats;
            config.DimStickers = dimMats;
            config.FocusStickers = focusMats;
            EditorUtility.SetDirty(config);
            return config;
        }

        private static Material CreateOrUpdateMaterial(
            string assetPath, Shader shader, Color baseColor, float smoothness, bool enableEmission, Color emissionColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", baseColor);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", baseColor);
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", smoothness);
            }
            if (mat.HasProperty("_Metallic"))
            {
                mat.SetFloat("_Metallic", 0f);
            }

            if (enableEmission && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", Color.black);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static PanelSettings CreateOrUpdatePanelSettings()
        {
            ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemeTssPath);
            if (theme == null)
            {
                throw new System.InvalidOperationException($"Missing runtime theme stylesheet at {ThemeTssPath}");
            }

            PanelSettings ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (ps == null)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(ps, PanelSettingsPath);
            }

            ps.themeStyleSheet = theme;
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(390, 844);
            // Expand ensures generous logical space on both tall phones and wide landscape Game Views.
            ps.screenMatchMode = PanelScreenMatchMode.Expand;
            EditorUtility.SetDirty(ps);
            return ps;
        }

        private static void BuildMainScene(CubeVisualConfig config, PanelSettings panelSettings)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.11f, 0.15f, 1f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            var orbitCam = camGo.AddComponent<OrbitCameraController>();
            orbitCam.ResetView();

            // Key Directional Light
            var keyLightGo = new GameObject("Directional Light");
            var keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.15f;
            keyLight.color = new Color(1f, 0.98f, 0.95f, 1f);
            keyLightGo.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
            keyLightGo.AddComponent<UniversalAdditionalLightData>();

            // Soft Fill Light (ensures back/bottom stickers stay readable)
            var fillLightGo = new GameObject("Fill Light");
            var fillLight = fillLightGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.intensity = 0.55f;
            fillLight.color = new Color(0.86f, 0.92f, 1f, 1f);
            fillLightGo.transform.rotation = Quaternion.Euler(-35f, 140f, 0f);
            fillLightGo.AddComponent<UniversalAdditionalLightData>();

            // Cube View
            var cubeGo = new GameObject("RubiksCube");
            var cubeView = cubeGo.AddComponent<CubeView>();
            var cubeSo = new SerializedObject(cubeView);
            cubeSo.FindProperty("_config").objectReferenceValue = config;
            cubeSo.ApplyModifiedPropertiesWithoutUndo();

            // UI Document
            var uiGo = new GameObject("AppUI");
            var uiDoc = uiGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            var uiController = uiGo.AddComponent<AppUiController>();
            uiController.UiDocument = uiDoc;

            // Bootstrap
            var appGo = new GameObject("AppBootstrap");
            var bootstrap = appGo.AddComponent<AppBootstrap>();
            bootstrap.VisualConfig = config;
            bootstrap.CubeView = cubeView;
            bootstrap.OrbitCamera = orbitCam;
            bootstrap.UiDocument = uiDoc;

            uiController.Bootstrap = bootstrap;

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
        }

        private static void EnsureFolder(string parent, string name)
        {
            string full = Path.Combine(parent, name);
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
