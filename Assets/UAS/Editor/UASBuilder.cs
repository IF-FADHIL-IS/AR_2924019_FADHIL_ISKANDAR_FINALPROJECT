using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public static class UASBuilder
{
    const string RootFolder = "Assets/UAS";
    const string MaterialsFolder = RootFolder + "/Materials";
    const string MarkerPath = RootFolder + "/Marker/UAS_Motherboard_Marker.jpg";
    const string LibraryPath = RootFolder + "/ReferenceImages/UAS_Motherboard_RL.asset";
    const string PrefabPath = RootFolder + "/Prefabs/UAS_Motherboard_Model.prefab";
    const string ScenePath = "Assets/Scenes/UAS_Motherboard.unity";
    const string LegacyScenePath = RootFolder + "/Scenes/UAS_Motherboard.unity";
    const string TemplateScenePath = "Assets/Scenes/Pertemuan12_ARInteraction.unity";
    const string AudioClipPath = "Assets/Audio/sfx_mesin.wav";

    const string Title = "Motherboard";
    const string Description =
        "Motherboard adalah papan sirkuit utama komputer yang menghubungkan dan mengatur komunikasi antara prosesor, RAM, penyimpanan, serta komponen perangkat keras lainnya.";

    [MenuItem("UAS/Fix Android AR Settings")]
    public static void FixAndroidSettings()
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
            new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        AssetDatabase.SaveAssets();
        Debug.Log("[UAS] Android: OpenGLES3, ARM64, minSdk 29.");
    }

    [MenuItem("UAS/Build Motherboard Assets")]
    public static void BuildAll()
    {
        FixAndroidSettings();
        EnsureFolders();

        var marker = ConfigureMarker();
        if (marker == null) throw new System.Exception("Marker tidak ditemukan: " + MarkerPath);

        var library = CreateLibrary(marker);
        var materials = CreateMaterials();
        var modelPrefab = CreateMotherboardPrefab(materials);

        MoveLegacySceneIfNeeded();
        CreateScene(library, modelPrefab);
        RegisterScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[UAS] Selesai: library, prefab, material, dan scene UAS_Motherboard dibuat.");
    }

    [MenuItem("UAS/Build Android APK")]
    public static void BuildAndroidApk()
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Build/UAS_AR_2924019_FADHIL_ISKANDAR.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        Debug.Log($"[UAS] Build {summary.result}: {summary.outputPath} ({summary.totalSize} bytes)");
        if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new System.Exception("Build Android gagal: " + summary.result);
    }

    static void EnsureFolders()
    {
        foreach (var path in new[]
                 {
                     RootFolder + "/Marker", RootFolder + "/Scripts", RootFolder + "/Editor",
                     RootFolder + "/Scenes", RootFolder + "/Prefabs", MaterialsFolder,
                     RootFolder + "/ReferenceImages", RootFolder + "/Documentation"
                 })
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parent = path.Substring(0, path.LastIndexOf('/'));
                var name = path.Substring(path.LastIndexOf('/') + 1);
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }

    static Texture2D ConfigureMarker()
    {
        var importer = AssetImporter.GetAtPath(MarkerPath) as TextureImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(MarkerPath);
            importer = AssetImporter.GetAtPath(MarkerPath) as TextureImporter;
        }
        if (importer == null) return null;

        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = false;
        importer.isReadable = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerPath);
    }

    static XRReferenceImageLibrary CreateLibrary(Texture2D marker)
    {
        var library = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        while (library.count > 0) library.RemoveAt(0);

        library.Add();
        library.SetTexture(0, marker, true);
        library.SetName(0, "Motherboard");
        library.SetSpecifySize(0, true);

        float aspect = marker.height / (float)marker.width;
        library.SetSize(0, new Vector2(0.21f, 0.21f * aspect));

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        return library;
    }

    static Dictionary<string, Material> CreateMaterials()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new System.Exception("Shader URP/Lit tidak ditemukan.");

        var result = new Dictionary<string, Material>();

        Material Make(string name, Color color, float metallic, float smoothness)
        {
            var path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            result[name] = material;
            return material;
        }

        Make("UAS_PCB", new Color(0.03f, 0.22f, 0.10f), 0.1f, 0.35f);
        Make("UAS_Chip", new Color(0.06f, 0.06f, 0.07f), 0.4f, 0.5f);
        Make("UAS_Metal", new Color(0.62f, 0.64f, 0.67f), 0.85f, 0.7f);
        Make("UAS_Slot", new Color(0.12f, 0.12f, 0.16f), 0.2f, 0.4f);
        Make("UAS_Gold", new Color(0.85f, 0.68f, 0.22f), 1f, 0.6f);
        Make("UAS_Heatsink", new Color(0.35f, 0.36f, 0.38f), 0.7f, 0.45f);
        Make("UAS_Red", new Color(0.7f, 0.08f, 0.08f), 0.2f, 0.4f);

        return result;
    }

    static GameObject CreateMotherboardPrefab(Dictionary<string, Material> materials)
    {
        var root = new GameObject("UAS_Motherboard_Model");
        root.transform.localScale = Vector3.one * 0.18f;

        var pcb = materials["UAS_PCB"];
        var chip = materials["UAS_Chip"];
        var metal = materials["UAS_Metal"];
        var slot = materials["UAS_Slot"];
        var gold = materials["UAS_Gold"];
        var heatsink = materials["UAS_Heatsink"];
        var red = materials["UAS_Red"];

        AddBox(root.transform, "PCB_Base", new Vector3(1.7f, 0.05f, 1.25f), Vector3.zero, pcb);

        AddBox(root.transform, "CPU_Socket", new Vector3(0.42f, 0.04f, 0.42f), new Vector3(-0.18f, 0.045f, 0.05f), chip);
        AddBox(root.transform, "CPU_Chip", new Vector3(0.24f, 0.025f, 0.24f), new Vector3(-0.18f, 0.075f, 0.05f), metal);
        AddBox(root.transform, "CPU_Retention", new Vector3(0.5f, 0.015f, 0.05f), new Vector3(-0.18f, 0.09f, -0.21f), metal);

        AddBox(root.transform, "VRM_Heatsink_L", new Vector3(0.16f, 0.09f, 0.34f), new Vector3(-0.62f, 0.07f, 0.28f), heatsink);
        AddBox(root.transform, "VRM_Heatsink_R", new Vector3(0.16f, 0.09f, 0.34f), new Vector3(-0.62f, 0.07f, -0.28f), heatsink);

        for (int i = 0; i < 4; i++)
        {
            float z = -0.33f + i * 0.17f;
            AddBox(root.transform, "RAM_Slot_" + i, new Vector3(0.05f, 0.05f, 0.62f), new Vector3(0.46f, 0.05f, z), slot);
            AddBox(root.transform, "RAM_Latch_" + i, new Vector3(0.05f, 0.03f, 0.04f), new Vector3(0.46f, 0.06f, z + 0.33f), gold);
        }

        for (int i = 0; i < 3; i++)
        {
            AddBox(root.transform, "PCIe_Slot_" + i, new Vector3(0.9f, 0.04f, 0.07f),
                new Vector3(-0.05f, 0.05f, -0.42f + i * 0.19f), slot);
        }

        AddBox(root.transform, "Chipset_Heatsink", new Vector3(0.3f, 0.04f, 0.3f), new Vector3(0.5f, 0.05f, -0.45f), heatsink);
        AddBox(root.transform, "M2_Slot", new Vector3(0.5f, 0.015f, 0.06f), new Vector3(0.05f, 0.045f, 0.2f), slot);
        AddBox(root.transform, "M2_Screw", new Vector3(0.03f, 0.01f, 0.03f), new Vector3(0.3f, 0.05f, 0.2f), gold);

        AddBox(root.transform, "IO_Shield", new Vector3(0.08f, 0.16f, 0.55f), new Vector3(-0.83f, 0.09f, 0.25f), metal);
        for (int i = 0; i < 4; i++)
        {
            AddBox(root.transform, "IO_Port_" + i, new Vector3(0.07f, 0.08f, 0.1f),
                new Vector3(-0.81f, 0.075f, -0.02f + i * 0.13f), i % 2 == 0 ? chip : red);
        }

        AddBox(root.transform, "ATX_24pin", new Vector3(0.09f, 0.12f, 0.36f), new Vector3(0.79f, 0.075f, 0.28f), chip);
        AddBox(root.transform, "EPS_8pin", new Vector3(0.3f, 0.1f, 0.09f), new Vector3(-0.35f, 0.075f, 0.575f), chip);

        for (int i = 0; i < 4; i++)
            AddBox(root.transform, "SATA_" + i, new Vector3(0.12f, 0.06f, 0.08f),
                new Vector3(0.55f + i * 0.02f, 0.06f, 0.5f - i * 0.1f), red);

        for (int i = 0; i < 8; i++)
        {
            float x = -0.45f + (i % 4) * 0.09f;
            float z = 0.42f - (i / 4) * 0.1f;
            AddCylinder(root.transform, "Capacitor_" + i, new Vector3(0.035f, 0.022f, 0.035f),
                new Vector3(x, 0.07f, z), metal);
        }

        AddCylinder(root.transform, "CMOS_Battery", new Vector3(0.11f, 0.01f, 0.11f),
            new Vector3(0.65f, 0.055f, 0.18f), metal);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void AddBox(Transform parent, string name, Vector3 size, Vector3 position, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    static void AddCylinder(Transform parent, string name, Vector3 size, Vector3 position, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    static void CreateScene(XRReferenceImageLibrary library, GameObject modelPrefab)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            AssetDatabase.DeleteAsset(ScenePath);

        if (!AssetDatabase.CopyAsset(TemplateScenePath, ScenePath))
            throw new System.Exception("Gagal menyalin scene template: " + TemplateScenePath);

        var scene = EditorSceneManager.OpenScene(ScenePath);

        var origin = GameObject.Find("XR Origin");
        if (origin == null) throw new System.Exception("XR Origin tidak ditemukan di scene template.");

        var manager = origin.GetComponent<ARTrackedImageManager>();
        if (manager == null) throw new System.Exception("ARTrackedImageManager tidak ditemukan di XR Origin.");
        manager.referenceLibrary = library;
        manager.trackedImagePrefab = null;

        var tracker = origin.AddComponent<MotherboardTracker>();
        tracker.modelPrefab = modelPrefab;
        tracker.referenceImageName = "Motherboard";

        var infoPanel = GameObject.Find("InfoPanel");
        if (infoPanel != null)
        {
            RemoveComponent<MultiMarkerSpawner>(infoPanel);
            RemoveComponent<ARTrackedImageManager>(infoPanel);
            RemoveComponent<XROrigin>(infoPanel);
        }

        var arUI = GameObject.Find("ARUIController");
        if (arUI == null) throw new System.Exception("ARUIController tidak ditemukan.");

        RemoveComponent<ARObjectController>(arUI);

        var interaction = arUI.AddComponent<MotherboardInteraction>();
        interaction.tracker = tracker;
        interaction.audioSource = arUI.GetComponent<AudioSource>();
        interaction.feedbackImage = CreateFeedbackImage(interaction);

        var info = arUI.AddComponent<MotherboardInfoPanel>();
        info.tracker = tracker;
        info.panelRoot = infoPanel;

        if (infoPanel != null)
        {
            var texts = infoPanel.GetComponentsInChildren<TMP_Text>(true);
            var title = texts.FirstOrDefault(t => t.gameObject.name == "TxtTitle");
            var description = texts.FirstOrDefault(t => t.gameObject.name == "TxtDescription");
            info.titleText = title;
            info.descriptionText = description;
            if (title != null) title.text = Title;
            if (description != null) description.text = Description;
        }

        CreateStatusDisplay(manager);

        WireButton("BtnRotateLeft", interaction.RotateLeft);
        WireButton("BtnRotateRight", interaction.RotateRight);
        WireButton("BtnScaleUp", interaction.ScaleUp);
        WireButton("BtnScaleDown", interaction.ScaleDown);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void CreateStatusDisplay(ARTrackedImageManager imageManager)
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        var go = new GameObject("ARStatusText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(canvas.transform, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(20f, 20f);
        rect.sizeDelta = new Vector2(760f, 280f);

        var text = go.GetComponent<TextMeshProUGUI>();
        var font = TMP_Settings.defaultFontAsset;
        if (font != null) text.font = font;
        text.fontSize = 24f;
        text.alignment = TextAlignmentOptions.BottomLeft;
        text.raycastTarget = false;
        text.text = "AR STATUS";

        var display = go.AddComponent<ARStatusDisplay>();
        display.statusText = text;
        display.imageManager = imageManager;
    }

    static Image CreateFeedbackImage(MotherboardInteraction interaction)
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null) return null;

        var go = new GameObject("FeedbackFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(canvas.transform, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-24f, -24f);
        rect.sizeDelta = new Vector2(56f, 56f);

        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.color = new Color(1f, 1f, 1f, 0.08f);
        return image;
    }

    static void WireButton(string buttonName, UnityEngine.Events.UnityAction action)
    {
        var go = GameObject.Find(buttonName);
        if (go == null)
        {
            Debug.LogWarning("[UAS] Tombol tidak ditemukan: " + buttonName);
            return;
        }

        var button = go.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogWarning("[UAS] Button component tidak ditemukan: " + buttonName);
            return;
        }

        button.onClick = new Button.ButtonClickedEvent();
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    static void RemoveComponent<T>(GameObject go) where T : Component
    {
        var component = go.GetComponent<T>();
        if (component != null) Object.DestroyImmediate(component);
    }

    static void MoveLegacySceneIfNeeded()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LegacyScenePath) == null) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            AssetDatabase.DeleteAsset(LegacyScenePath);
            return;
        }

        var error = AssetDatabase.MoveAsset(LegacyScenePath, ScenePath);
        if (!string.IsNullOrEmpty(error))
            Debug.LogWarning("[UAS] Gagal memindahkan scene lama: " + error);
    }

    static void RegisterScene()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s => s.path == LegacyScenePath);
        var index = scenes.FindIndex(s => s.path == ScenePath);
        if (index < 0)
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        else
            scenes[index] = new EditorBuildSettingsScene(ScenePath, true);

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
