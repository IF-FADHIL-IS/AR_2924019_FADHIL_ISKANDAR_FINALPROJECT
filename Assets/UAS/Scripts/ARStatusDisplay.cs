using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

[DisallowMultipleComponent]
public class ARStatusDisplay : MonoBehaviour
{
    [SerializeField] TMP_Text m_Text;
    [SerializeField] ARTrackedImageManager m_ImageManager;

    public TMP_Text statusText { get => m_Text; set => m_Text = value; }
    public ARTrackedImageManager imageManager { get => m_ImageManager; set => m_ImageManager = value; }

    readonly StringBuilder m_Builder = new StringBuilder();

    void Update()
    {
        if (m_Text == null) return;

        var state = ARSession.state;
        var reason = ARSession.notTrackingReason;
        var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        var loader = manager != null && manager.activeLoader != null ? manager.activeLoader.name : "tidak ada";
        bool imageTrackingReady = m_ImageManager != null && m_ImageManager.subsystem != null;

        m_Builder.Clear();
        m_Builder.AppendLine("<b>AR STATUS</b>");
        m_Builder.AppendLine("Session: " + state);
        m_Builder.AppendLine("Reason: " + reason);
        m_Builder.AppendLine("XR Loader: " + loader);
        m_Builder.AppendLine("Image Tracking: " + (imageTrackingReady ? "aktif" : "tidak aktif"));
#if UNITY_ANDROID && !UNITY_EDITOR
        m_Builder.AppendLine("Camera permission: " +
            (UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.CAMERA") ? "diberikan" : "belum"));
#else
        m_Builder.AppendLine("Camera permission: (Editor)");
#endif

        if (state == ARSessionState.Unsupported)
            m_Builder.Append("ARCore tidak didukung/tidak terpasang di perangkat ini.");
        else if (state == ARSessionState.NeedsInstall)
            m_Builder.Append("ARCore (Google Play Services for AR) perlu dipasang/diupdate.");

        m_Text.text = m_Builder.ToString();
        m_Text.color = state == ARSessionState.SessionTracking
            ? new Color(0.4f, 1f, 0.5f)
            : state == ARSessionState.Unsupported
                ? new Color(1f, 0.35f, 0.35f)
                : new Color(1f, 0.85f, 0.3f);
    }
}
