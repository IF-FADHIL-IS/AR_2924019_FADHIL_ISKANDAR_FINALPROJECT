using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARTrackedImageManager))]
[DisallowMultipleComponent]
public class MotherboardTracker : MonoBehaviour
{
    [SerializeField] GameObject m_ModelPrefab;
    [SerializeField] string m_ReferenceImageName = "Motherboard";
    [SerializeField] float m_HideDelay = 0.2f;

    public event Action<Transform> targetChanged;

    public GameObject modelPrefab { get => m_ModelPrefab; set => m_ModelPrefab = value; }
    public string referenceImageName { get => m_ReferenceImageName; set => m_ReferenceImageName = value; }
    public Transform currentTarget { get; private set; }
    public bool isTracked => currentTarget != null;

    ARTrackedImageManager m_Manager;
    readonly Dictionary<TrackableId, ImageInstance> m_Instances = new Dictionary<TrackableId, ImageInstance>();
    readonly Dictionary<string, ImageInstance> m_InstancesByName = new Dictionary<string, ImageInstance>();

    sealed class ImageInstance
    {
        public GameObject gameObject;
        public TrackableId trackableId;
        public float lastSeen;
    }

    void Awake() => m_Manager = GetComponent<ARTrackedImageManager>();

    void OnEnable()
    {
        if (m_Manager != null)
            m_Manager.trackablesChanged.AddListener(OnTrackablesChanged);
    }

    void OnDisable()
    {
        if (m_Manager != null)
            m_Manager.trackablesChanged.RemoveListener(OnTrackablesChanged);
    }

    void OnTrackablesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (var image in args.added) Handle(image);
        foreach (var image in args.updated) Handle(image);
        foreach (var removed in args.removed) HandleRemoved(removed.Key);
    }

    void Handle(ARTrackedImage image)
    {
        if (image == null || m_ModelPrefab == null) return;
        if (image.referenceImage.name != m_ReferenceImageName) return;

        var name = image.referenceImage.name;
        if (!m_InstancesByName.TryGetValue(name, out var instance) || instance.gameObject == null)
        {
            var go = Instantiate(m_ModelPrefab);
            go.name = m_ModelPrefab.name + " (Tracked)";
            instance = new ImageInstance { gameObject = go };
            m_InstancesByName[name] = instance;
        }

        instance.trackableId = image.trackableId;
        m_Instances[image.trackableId] = instance;

        if (image.trackingState != TrackingState.Tracking) return;

        instance.lastSeen = Time.time;
        if (!instance.gameObject.activeSelf) instance.gameObject.SetActive(true);
        instance.gameObject.transform.SetPositionAndRotation(
            image.transform.position, image.transform.rotation);
    }

    void HandleRemoved(TrackableId trackableId)
    {
        m_Instances.Remove(trackableId);

        foreach (var instance in m_InstancesByName.Values)
        {
            if (instance.gameObject == null) continue;
            if (!m_Instances.ContainsValue(instance))
                instance.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        Transform best = null;
        float newest = float.NegativeInfinity;

        foreach (var instance in m_Instances.Values)
        {
            if (instance.gameObject == null) continue;

            bool visible = Time.time - instance.lastSeen <= m_HideDelay;
            if (instance.gameObject.activeSelf != visible)
                instance.gameObject.SetActive(visible);

            if (visible && instance.lastSeen > newest)
            {
                newest = instance.lastSeen;
                best = instance.gameObject.transform;
            }
        }

        if (best != currentTarget)
        {
            currentTarget = best;
            targetChanged?.Invoke(best);
        }
    }
}
