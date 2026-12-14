using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class MotherboardInteraction : MonoBehaviour
{
    [SerializeField] MotherboardTracker m_Tracker;

    [Header("Rotation")]
    [SerializeField] float m_RotateStep = 15f;

    [Header("Scale")]
    [SerializeField] float m_ScaleFactor = 1.15f;
    [SerializeField] float m_MinMultiplier = 0.4f;
    [SerializeField] float m_MaxMultiplier = 3f;

    [Header("Feedback")]
    [SerializeField] AudioSource m_AudioSource;
    [SerializeField] Image m_FeedbackImage;
    [SerializeField] Color m_FeedbackColor = new Color(0.2f, 0.9f, 1f, 1f);
    [SerializeField] float m_FeedbackCooldown = 0.15f;

    Transform m_Target;
    Vector3 m_BaseScale = Vector3.one;
    float m_Multiplier = 1f;
    float m_LastFeedbackTime = -10f;
    Color m_DefaultFeedbackColor;
    Coroutine m_FlashRoutine;

    public MotherboardTracker tracker { get => m_Tracker; set => m_Tracker = value; }
    public AudioSource audioSource { get => m_AudioSource; set => m_AudioSource = value; }
    public Image feedbackImage { get => m_FeedbackImage; set => m_FeedbackImage = value; }

    void Awake()
    {
        if (m_FeedbackImage != null)
            m_DefaultFeedbackColor = m_FeedbackImage.color;
    }

    public void RotateLeft() => Rotate(-m_RotateStep);
    public void RotateRight() => Rotate(m_RotateStep);
    public void ScaleUp() => Scale(m_ScaleFactor);
    public void ScaleDown() => Scale(1f / m_ScaleFactor);

    Transform GetTarget()
    {
        if (m_Tracker == null || m_Tracker.currentTarget == null)
        {
            Debug.LogWarning("Marker Motherboard belum terdeteksi. Arahkan kamera ke marker.");
            return null;
        }

        var target = m_Tracker.currentTarget;
        if (target != m_Target)
        {
            m_Target = target;
            m_BaseScale = target.localScale;
            m_Multiplier = 1f;
        }
        return target;
    }

    void Rotate(float degrees)
    {
        var target = GetTarget();
        if (target == null) return;

        target.Rotate(0f, degrees, 0f, Space.Self);
        PlayFeedback();
    }

    void Scale(float factor)
    {
        var target = GetTarget();
        if (target == null) return;

        m_Multiplier = Mathf.Clamp(m_Multiplier * factor, m_MinMultiplier, m_MaxMultiplier);
        target.localScale = m_BaseScale * m_Multiplier;
        PlayFeedback();
    }

    void PlayFeedback()
    {
        if (Time.unscaledTime - m_LastFeedbackTime < m_FeedbackCooldown) return;
        m_LastFeedbackTime = Time.unscaledTime;

        if (m_AudioSource != null && m_AudioSource.clip != null)
        {
            m_AudioSource.Stop();
            m_AudioSource.Play();
        }

        if (m_FeedbackImage != null && isActiveAndEnabled)
        {
            if (m_FlashRoutine != null) StopCoroutine(m_FlashRoutine);
            m_FlashRoutine = StartCoroutine(FlashFeedback());
        }
    }

    IEnumerator FlashFeedback()
    {
        const float duration = 0.18f;
        float start = Time.unscaledTime;

        while (Time.unscaledTime - start < duration)
        {
            float t = (Time.unscaledTime - start) / duration;
            m_FeedbackImage.color = Color.Lerp(m_FeedbackColor, m_DefaultFeedbackColor, t);
            yield return null;
        }

        m_FeedbackImage.color = m_DefaultFeedbackColor;
        m_FlashRoutine = null;
    }
}
