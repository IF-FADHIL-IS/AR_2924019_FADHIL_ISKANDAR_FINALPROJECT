using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public static class UASValidator
{
    const string ScenePath = "Assets/Scenes/UAS_Motherboard.unity";
    const string PrefabPath = "Assets/UAS/Prefabs/UAS_Motherboard_Model.prefab";

    [MenuItem("UAS/Validate Motherboard Scene")]
    public static void Validate()
    {
        int failures = 0;

        void Check(bool condition, string message)
        {
            if (condition)
            {
                Debug.Log("[UAS-TEST] PASS: " + message);
            }
            else
            {
                failures++;
                Debug.LogError("[UAS-TEST] FAIL: " + message);
            }
        }

        EditorSceneManager.OpenScene(ScenePath);

        var managers = Object.FindObjectsByType<ARTrackedImageManager>(FindObjectsSortMode.None);
        Check(managers.Length == 1, $"Tepat satu ARTrackedImageManager (ditemukan {managers.Length})");

        var origins = Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None);
        Check(origins.Length == 1, $"Tepat satu XROrigin (ditemukan {origins.Length})");

        var tracker = Object.FindFirstObjectByType<MotherboardTracker>();
        var interaction = Object.FindFirstObjectByType<MotherboardInteraction>();
        var panel = Object.FindFirstObjectByType<MotherboardInfoPanel>();

        Check(tracker != null, "MotherboardTracker ada di scene");
        Check(interaction != null, "MotherboardInteraction ada di scene");
        Check(panel != null, "MotherboardInfoPanel ada di scene");

        if (tracker != null)
        {
            Check(tracker.modelPrefab != null, "Prefab motherboard terhubung ke tracker");
            Check(tracker.referenceImageName == "Motherboard", "Nama reference image = Motherboard");
        }

        if (managers.Length == 1)
        {
            Check(managers[0].trackedImagePrefab == null,
                "Tracked Image Prefab kosong (tidak ada spawn ganda dari AR Foundation)");

            if (managers[0].referenceLibrary is XRReferenceImageLibrary library)
            {
                Check(library.count == 1, $"Library berisi satu marker (ditemukan {library.count})");
                if (library.count == 1)
                {
                    var image = library[0];
                    Check(image.name == "Motherboard", "Nama marker di library = Motherboard");
                    Check(image.texture != null, "Marker memiliki tekstur");
                    Check(image.texture == null || image.texture.isReadable, "Tekstur marker readable");
                    Check(image.specifySize && image.width > 0 && image.height > 0,
                        $"Ukuran fisik marker diisi ({image.width} x {image.height} m)");
                }
            }
            else
            {
                Check(false, "Reference Image Library terhubung ke manager");
            }
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Check(prefab != null, "Prefab UAS_Motherboard_Model ada");
        if (prefab != null)
        {
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            Check(renderers.Length >= 20, $"Prefab motherboard memiliki banyak bagian ({renderers.Length} renderer)");
            Check(prefab.GetComponentsInChildren<Transform>(true).All(t => !t.name.Contains("Tree")),
                "Prefab tidak memakai model pohon");
        }

        var buttons = new[]
        {
            ("BtnRotateLeft", "RotateLeft"),
            ("BtnRotateRight", "RotateRight"),
            ("BtnScaleUp", "ScaleUp"),
            ("BtnScaleDown", "ScaleDown"),
        };

        foreach (var (buttonName, methodName) in buttons)
        {
            var buttonGo = GameObject.Find(buttonName);
            var button = buttonGo != null ? buttonGo.GetComponent<Button>() : null;
            bool wired = button != null
                         && button.onClick.GetPersistentEventCount() == 1
                         && button.onClick.GetPersistentMethodName(0) == methodName
                         && (interaction == null || button.onClick.GetPersistentTarget(0) == interaction);
            Check(wired, $"Tombol {buttonName} memanggil {methodName} pada MotherboardInteraction");
        }

        if (panel != null)
        {
            Check(panel.panelRoot != null && panel.titleText != null && panel.descriptionText != null,
                "Info Panel terhubung (root, judul, deskripsi)");
            Check(panel.titleText != null && panel.titleText.text == "Motherboard", "Judul info panel = Motherboard");
            Check(panel.descriptionText != null && panel.descriptionText.text.StartsWith("Motherboard adalah"),
                "Deskripsi info panel terisi");
        }

        Check(Object.FindObjectsByType<MultiMarkerSpawner>(FindObjectsSortMode.None).Length == 0,
            "MultiMarkerSpawner lama tidak ada di scene UAS");
        Check(Object.FindObjectsByType<ARObjectController>(FindObjectsSortMode.None).Length == 0,
            "ARObjectController lama tidak ada di scene UAS");

        var camera = Camera.main;
        Check(camera != null && camera.GetComponent<ARCameraManager>() != null && camera.GetComponent<ARCameraBackground>() != null,
            "Main Camera memiliki ARCameraManager dan ARCameraBackground");
        Check(Object.FindFirstObjectByType<ARSession>() != null, "ARSession ada di scene");

        int missingScripts = 0;
        foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        foreach (var component in root.GetComponentsInChildren<Component>(true))
            if (component == null) missingScripts++;
        Check(missingScripts == 0, $"Tidak ada Missing Script di scene (ditemukan {missingScripts})");

        var statusDisplay = Object.FindFirstObjectByType<ARStatusDisplay>();
        Check(statusDisplay != null && statusDisplay.statusText != null && statusDisplay.imageManager != null,
            "Panel diagnostik ARStatusDisplay terhubung");

        var graphicsApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
        Check(graphicsApis.Length == 1 && graphicsApis[0] == UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3,
            "Graphics API Android = OpenGLES3");
        Check((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "Android ARM64 aktif");
        Check((int)PlayerSettings.Android.minSdkVersion >= 24, "Android minSdk >= 24");
        Check(EditorBuildSettings.scenes.Any(s => s.path == ScenePath && s.enabled),
            "Scene UAS ada di Build Settings dan aktif");

        Debug.Log($"[UAS-TEST] SELESAI: {failures} kegagalan");
        if (failures > 0)
            throw new System.Exception($"[UAS-TEST] {failures} pemeriksaan gagal");
    }
}
