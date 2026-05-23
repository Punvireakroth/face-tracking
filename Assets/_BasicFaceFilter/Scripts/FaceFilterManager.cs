using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

namespace FaceTracking.Filters
{
    /// <summary>
    /// Loads filter presets, applies them to tracked faces, and builds an on-screen filter picker UI.
    /// </summary>
    [DisallowMultipleComponent]
    public class FaceFilterManager : MonoBehaviour
    {
        const string k_PresetsResourcePath = "FaceFilters";

        [SerializeField]
        ARFaceManager m_FaceManager;

        [SerializeField]
        FaceFilterPreset[] m_FilterPresets;

        [SerializeField]
        int m_StartingFilterIndex;

        [Header("UI")]
        [SerializeField]
        bool m_CreatePickerUI = true;

        readonly List<FaceFilterApplier> m_ActiveAppliers = new();

        int m_CurrentFilterIndex;
        Text m_FilterNameLabel;

        public IReadOnlyList<FaceFilterPreset> FilterPresets => m_FilterPresets;

        public FaceFilterPreset CurrentFilter =>
            m_FilterPresets != null && m_FilterPresets.Length > 0
                ? m_FilterPresets[m_CurrentFilterIndex]
                : null;

        void Awake()
        {
            if (m_FaceManager == null)
                m_FaceManager = FindAnyObjectByType<ARFaceManager>();

            if (m_FilterPresets == null || m_FilterPresets.Length == 0)
            {
                m_FilterPresets = Resources.LoadAll<FaceFilterPreset>(k_PresetsResourcePath);
                System.Array.Sort(m_FilterPresets, (a, b) => string.CompareOrdinal(a.name, b.name));
            }

            m_CurrentFilterIndex = Mathf.Clamp(m_StartingFilterIndex, 0, Mathf.Max(0, m_FilterPresets.Length - 1));

            if (m_CreatePickerUI)
                BuildPickerUI();
        }

        void OnEnable()
        {
            if (m_FaceManager != null)
                m_FaceManager.trackablesChanged.AddListener(OnFacesChanged);
        }

        void OnDisable()
        {
            if (m_FaceManager != null)
                m_FaceManager.trackablesChanged.RemoveListener(OnFacesChanged);

            m_ActiveAppliers.Clear();
        }

        void OnFacesChanged(ARTrackablesChangedEventArgs<ARFace> changes)
        {
            foreach (var face in changes.added)
                RegisterApplier(face);

            if (changes.removed.Count > 0)
                m_ActiveAppliers.RemoveAll(a => a == null);

            UpdateFilterLabel();
        }

        void RegisterApplier(ARFace face)
        {
            var applier = face.GetComponent<FaceFilterApplier>();
            if (applier == null)
                applier = face.gameObject.AddComponent<FaceFilterApplier>();

            if (!m_ActiveAppliers.Contains(applier))
                m_ActiveAppliers.Add(applier);

            applier.Apply(CurrentFilter);
        }

        public void NextFilter()
        {
            if (m_FilterPresets == null || m_FilterPresets.Length == 0)
                return;

            m_CurrentFilterIndex = (m_CurrentFilterIndex + 1) % m_FilterPresets.Length;
            ApplyToAllFaces(CurrentFilter);
        }

        public void PreviousFilter()
        {
            if (m_FilterPresets == null || m_FilterPresets.Length == 0)
                return;

            m_CurrentFilterIndex--;
            if (m_CurrentFilterIndex < 0)
                m_CurrentFilterIndex = m_FilterPresets.Length - 1;

            ApplyToAllFaces(CurrentFilter);
        }

        public void ApplyFilterByIndex(int index)
        {
            if (m_FilterPresets == null || m_FilterPresets.Length == 0)
                return;

            m_CurrentFilterIndex = Mathf.Clamp(index, 0, m_FilterPresets.Length - 1);
            ApplyToAllFaces(CurrentFilter);
        }

        void ApplyToAllFaces(FaceFilterPreset preset)
        {
            m_ActiveAppliers.RemoveAll(a => a == null);

            foreach (var applier in m_ActiveAppliers)
                applier.Apply(preset);

            UpdateFilterLabel();
        }

        void UpdateFilterLabel()
        {
            if (m_FilterNameLabel == null)
                return;

            var preset = CurrentFilter;
            m_FilterNameLabel.text = preset != null ? preset.displayName : "No Filter";
        }

        void BuildPickerUI()
        {
            if (FindAnyObjectByType<FaceFilterUI>() != null)
                return;

            var uiRoot = new GameObject("Face Filter UI");
            uiRoot.transform.SetParent(transform, false);
            var ui = uiRoot.AddComponent<FaceFilterUI>();
            ui.Initialize(this, out m_FilterNameLabel);
        }
    }

    /// <summary>
    /// Runtime-built bottom bar for switching filters on device.
    /// </summary>
    [DisallowMultipleComponent]
    public class FaceFilterUI : MonoBehaviour
    {
        public void Initialize(FaceFilterManager manager, out Text filterNameLabel)
        {
            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            var panel = CreatePanel(canvasGo.transform, "Filter Bar",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f), new Vector2(900f, 160f), new Vector2(0f, 40f),
                new Color(0f, 0f, 0f, 0.55f));

            var prevButton = CreateButton(panel.transform, "<", new Vector2(0f, 0.5f), new Vector2(120f, 120f),
                new Vector2(70f, 0f));
            prevButton.onClick.AddListener(manager.PreviousFilter);

            var nextButton = CreateButton(panel.transform, ">", new Vector2(1f, 0.5f), new Vector2(120f, 120f),
                new Vector2(-70f, 0f));
            nextButton.onClick.AddListener(manager.NextFilter);

            var labelGo = new GameObject("Filter Name");
            labelGo.transform.SetParent(panel.transform, false);
            var labelRect = labelGo.AddComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.2f, 0f);
            labelRect.anchorMax = new Vector2(0.8f, 1f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            filterNameLabel = labelGo.AddComponent<Text>();
            filterNameLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            filterNameLabel.fontSize = 36;
            filterNameLabel.alignment = TextAnchor.MiddleCenter;
            filterNameLabel.color = Color.white;
            filterNameLabel.text = manager.CurrentFilter != null ? manager.CurrentFilter.displayName : "Filters";

            var hintGo = new GameObject("Hint");
            hintGo.transform.SetParent(canvasGo.transform, false);
            var hintRect = hintGo.AddComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0.5f, 0f);
            hintRect.anchorMax = new Vector2(0.5f, 0f);
            hintRect.pivot = new Vector2(0.5f, 0f);
            hintRect.sizeDelta = new Vector2(900f, 50f);
            hintRect.anchoredPosition = new Vector2(0f, 210f);

            var hint = hintGo.AddComponent<Text>();
            hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hint.fontSize = 24;
            hint.alignment = TextAnchor.MiddleCenter;
            hint.color = new Color(1f, 1f, 1f, 0.75f);
            hint.text = "Tap arrows to change filter";
        }

        static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 size, Vector2 anchoredPosition, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            var image = go.AddComponent<Image>();
            image.color = color;
            return rect;
        }

        static Button CreateButton(Transform parent, string label, Vector2 anchor, Vector2 size, Vector2 anchoredPosition)
        {
            var go = new GameObject(label + " Button");
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;

            var image = go.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.18f);

            var button = go.AddComponent<Button>();

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 48;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;

            return button;
        }
    }
}
