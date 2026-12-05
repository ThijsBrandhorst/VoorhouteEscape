using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SchoolEscape.Stealth;

namespace SchoolEscape.UI
{
    /// <summary>
    /// Banner at the top of the screen: "LET OP: DIT GEBIED IS NIET TOEGANKELIJK".
    /// Shown when the player enters a zone with a message (with a per-zone cooldown so it never spams).
    /// Other systems can call ShowWarning() too (e.g. "De conciërge is dichtbij!" in later phases).
    /// Place on the "StealthSystems" object.
    /// </summary>
    public sealed class SupervisorWarningUI : MonoBehaviour
    {
        [SerializeField] private ZoneManager zoneManager;
        [SerializeField] private int sortingOrder = 18;
        [SerializeField, Min(0.5f)] private float displaySeconds = 3.5f;
        [SerializeField] private Color restrictedColor = new Color(1f, 0.55f, 0.35f);
        [SerializeField] private Color monitoredColor = new Color(1f, 0.8f, 0.35f);
        [SerializeField] private Color safeColor = new Color(0.55f, 0.9f, 0.65f);
        [SerializeField] private Color defaultColor = Color.white;

        private readonly Dictionary<SchoolZone, float> _lastShown = new Dictionary<SchoolZone, float>();
        private CanvasGroup _group;
        private TextMeshProUGUI _message, _subtitle;
        private AudioSource _audio;
        private float _until;

        private void Awake()
        {
            if (zoneManager == null) zoneManager = FindFirstObjectByType<ZoneManager>();
            Build();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            if (zoneManager != null) zoneManager.ZoneEntered += OnZoneEntered;
        }

        private void OnDisable()
        {
            if (zoneManager != null) zoneManager.ZoneEntered -= OnZoneEntered;
        }

        private void OnZoneEntered(SchoolZone zone)
        {
            if (!zone.ShowEntryMessage) return;
            string message = zone.EntryMessage;
            if (string.IsNullOrEmpty(message)) return;

            if (_lastShown.TryGetValue(zone, out float last) && Time.unscaledTime - last < zone.MessageCooldown) return;
            _lastShown[zone] = Time.unscaledTime;

            Color color;
            switch (zone.Type)
            {
                case ZoneType.Restricted: color = restrictedColor; break;
                case ZoneType.HighSupervision: color = monitoredColor; break;
                case ZoneType.Safe: color = safeColor; break;
                default: color = defaultColor; break;
            }

            ShowWarning(message, zone.ShowZoneName ? zone.DisplayName : string.Empty, color);
            if (zone.EntrySound != null) _audio.PlayOneShot(zone.EntrySound);
        }

        /// <summary>Shows a banner. Public so other systems can use it.</summary>
        public void ShowWarning(string message, string subtitle, Color color)
        {
            _message.text = message;
            _message.color = color;
            _subtitle.text = subtitle;
            _subtitle.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
            _until = Time.unscaledTime + displaySeconds;
            _group.alpha = 1f;
            _group.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_group.gameObject.activeSelf) return;
            float left = _until - Time.unscaledTime;
            if (left <= 0f) _group.gameObject.SetActive(false);
            else _group.alpha = Mathf.Clamp01(left / 0.6f);
        }

        private void Build()
        {
            Canvas canvas = UiKit.CreateCanvas(transform, "WarningCanvas", sortingOrder);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;

            Image panel = UiKit.CreatePanel(canvas.transform, "Banner", new Color(0f, 0f, 0f, 0.65f), true, false);
            UiKit.Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(100f, 60f));
            UiKit.AddVLayout(panel.gameObject, 2f, 0, TextAnchor.MiddleCenter, false).padding = new RectOffset(40, 40, 16, 16);
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _message = UiKit.CreateText(panel.transform, "Message", "", 34, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            _message.textWrappingMode = TextWrappingModes.NoWrap;
            _subtitle = UiKit.CreateText(panel.transform, "Subtitle", "", 24, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Center);
            _subtitle.textWrappingMode = TextWrappingModes.NoWrap;

            _group = panel.gameObject.AddComponent<CanvasGroup>();
            panel.gameObject.SetActive(false);
        }
    }
}
