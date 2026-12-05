using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SchoolEscape.Stealth;

namespace SchoolEscape.UI
{
    /// <summary>
    /// Subtle "TOEZICHT: RUSTIG" meter in the top-left corner. Built in code.
    /// Place on the "StealthSystems" object.
    /// </summary>
    public sealed class SuspicionMeterUI : MonoBehaviour
    {
        [SerializeField] private SuspicionManager manager;
        [SerializeField] private int sortingOrder = 15;
        [Tooltip("Fade the meter out while everything is calm. Turn off for an always-visible meter (clearer for younger players).")]
        [SerializeField] private bool hideWhenCalm = true;
        [SerializeField, Min(0.1f)] private float fadeSpeed = 3f;
        [SerializeField, Min(0.1f)] private float fillSmoothing = 6f;
        [Tooltip("Colours for Calm, Alert, Suspicious, Searching, Caught.")]
        [SerializeField] private Color[] levelColors =
        {
            new Color(0.44f, 0.81f, 0.59f),
            new Color(0.95f, 0.79f, 0.30f),
            new Color(0.95f, 0.60f, 0.29f),
            new Color(0.92f, 0.34f, 0.34f),
            new Color(0.73f, 0.42f, 0.85f)
        };
        [Header("Audio (optional)")]
        [SerializeField] private AudioClip levelUpClip;
        [SerializeField, Range(0f, 1f)] private float levelUpVolume = 0.5f;

        private CanvasGroup _group;
        private RectTransform _fill, _root;
        private Image _fillImage;
        private TextMeshProUGUI _label;
        private AudioSource _audio;
        private float _shown, _punch;

        private void Awake()
        {
            if (manager == null) manager = FindFirstObjectByType<SuspicionManager>();
        }

        private void Start()
        {
            if (manager == null || manager.Settings == null)
            {
                Debug.LogError("SuspicionMeterUI: no SuspicionManager found.", this);
                enabled = false;
                return;
            }
            Build();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;

            manager.LevelChanged += OnLevelChanged;
            RefreshLabel();
            _group.alpha = hideWhenCalm ? 0f : 1f;
        }

        private void OnDestroy()
        {
            if (manager != null) manager.LevelChanged -= OnLevelChanged;
        }

        private void OnLevelChanged(SuspicionLevel from, SuspicionLevel to)
        {
            RefreshLabel();
            if (to > from)
            {
                _punch = 1f;
                if (levelUpClip != null) _audio.PlayOneShot(levelUpClip, levelUpVolume);
            }
        }

        private void RefreshLabel()
        {
            SuspicionLevel level = manager.Level;
            _label.text = "TOEZICHT: " + level.ToDutch().ToUpperInvariant();
            Color c = levelColors[Mathf.Clamp((int)level, 0, levelColors.Length - 1)];
            _fillImage.color = c;
            _label.color = Color.Lerp(Color.white, c, 0.5f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            _shown = Mathf.Lerp(_shown, manager.Normalized, 1f - Mathf.Exp(-fillSmoothing * dt));
            _fill.anchorMax = new Vector2(Mathf.Clamp01(_shown), 1f);

            bool visible = !hideWhenCalm || manager.Level != SuspicionLevel.Calm || manager.Value > 0.5f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, visible ? 1f : 0f, fadeSpeed * dt);

            if (_punch > 0f)
            {
                _punch = Mathf.MoveTowards(_punch, 0f, 3f * dt);
                _root.localScale = Vector3.one * (1f + _punch * 0.12f);
            }
        }

        private void Build()
        {
            Canvas canvas = UiKit.CreateCanvas(transform, "SuspicionCanvas", sortingOrder);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            _group = canvas.gameObject.AddComponent<CanvasGroup>();

            Image panel = UiKit.CreatePanel(canvas.transform, "Meter", new Color(0f, 0f, 0f, 0.5f), true, false);
            _root = panel.rectTransform;
            UiKit.Place(_root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -36f), new Vector2(380f, 82f));
            _root.pivot = new Vector2(0f, 1f);

            _label = UiKit.CreateText(panel.transform, "Label", "", 26, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiKit.SetRect(_label.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(18f, 0f), new Vector2(-18f, -6f));

            Image bar = UiKit.CreatePanel(panel.transform, "Bar", new Color(1f, 1f, 1f, 0.15f), true, false);
            UiKit.SetRect(bar.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(18f, 12f), new Vector2(-18f, -2f));

            _fillImage = UiKit.CreatePanel(bar.transform, "Fill", levelColors[0], false, false);
            _fill = _fillImage.rectTransform;
            UiKit.SetRect(_fill, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);

            // Tick marks where each level starts
            SuspicionSettings s = manager.Settings;
            float[] thresholds = { s.AlertThreshold, s.SuspiciousThreshold, s.SearchingThreshold };
            foreach (float t in thresholds)
            {
                float x = Mathf.Clamp01(t / s.CaughtThreshold);
                Image tick = UiKit.CreatePanel(bar.transform, "Tick", new Color(0f, 0f, 0f, 0.55f), false, false);
                UiKit.SetRect(tick.rectTransform, new Vector2(x, 0f), new Vector2(x, 1f), new Vector2(-1.5f, 0f), new Vector2(1.5f, 0f));
            }
        }
    }
}
