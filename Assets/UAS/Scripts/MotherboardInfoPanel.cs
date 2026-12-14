using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class MotherboardInfoPanel : MonoBehaviour
{
    [SerializeField] MotherboardTracker m_Tracker;
    [SerializeField] GameObject m_PanelRoot;
    [SerializeField] TMP_Text m_TitleText;
    [SerializeField] TMP_Text m_DescriptionText;
    [SerializeField] string m_Title = "Motherboard";
    [SerializeField, TextArea] string m_Description =
        "Motherboard adalah papan sirkuit utama komputer yang menghubungkan dan mengatur komunikasi antara prosesor, RAM, penyimpanan, serta komponen perangkat keras lainnya.";

    public MotherboardTracker tracker { get => m_Tracker; set => m_Tracker = value; }
    public GameObject panelRoot { get => m_PanelRoot; set => m_PanelRoot = value; }
    public TMP_Text titleText { get => m_TitleText; set => m_TitleText = value; }
    public TMP_Text descriptionText { get => m_DescriptionText; set => m_DescriptionText = value; }

    void OnEnable()
    {
        if (m_Tracker != null) m_Tracker.targetChanged += OnTargetChanged;
    }

    void OnDisable()
    {
        if (m_Tracker != null) m_Tracker.targetChanged -= OnTargetChanged;
    }

    void Start() => OnTargetChanged(m_Tracker != null ? m_Tracker.currentTarget : null);

    void OnTargetChanged(Transform target)
    {
        bool visible = target != null;
        if (m_PanelRoot != null) m_PanelRoot.SetActive(visible);
        if (!visible) return;

        if (m_TitleText != null) m_TitleText.text = m_Title;
        if (m_DescriptionText != null) m_DescriptionText.text = m_Description;
    }
}
