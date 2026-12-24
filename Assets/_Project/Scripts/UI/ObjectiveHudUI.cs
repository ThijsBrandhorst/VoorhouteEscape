using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SchoolEscape.Objectives;

namespace SchoolEscape.UI
{
    /// <summary>
    /// The goal panel in the top right ("DOEL"): the current objective, its steps with [x] / [ ] and a tip after a while.
    /// Press Tab to see all goals. A banner appears when a goal is completed. Place on "ObjectiveSystems".
    /// </summary>
    [AddComponentMenu("School Escape/Objectives/Objective HUD")]
    public sealed class ObjectiveHudUI : MonoBehaviour
    {
        [SerializeField] private ObjectiveManager manager;
        [SerializeField] private int sortingOrder = 12;

        [Header("Texts (Dutch)")]
        [SerializeField] private string headerText = "DOEL";
        [SerializeField] private string waitingText = "Kijk goed rond!";
        [SerializeField] private string expandedHeader = "ALLE DOELEN";
        [SerializeField] private string expandHint = "Tab = alle doelen";
        [SerializeField] private string bonusPrefix = "Bonus: ";
        [SerializeField] private string tipPrefix = "Tip: ";
        [SerializeField] private string bannerTitle = "DOEL GEHAALD!";

        [Header("Look")]
        [SerializeField, Min(1f)] private float bannerSeconds = 3.5f;
        [SerializeField] private Color accentColor = new Color(1f, 0.85f, 0.35f);
        [SerializeField] private Color doneColor = new Color(0.48f, 0.88f, 0.63f);
        [SerializeField] private Color dimColor = new Color(1f, 1f, 1f, 0.65f);

        private readonly StringBuilder _sb = new StringBuilder(256);
        private RectTransform _panel;
        private TextMeshProUGUI _header, _title, _steps, _hint, _extra, _footer;
        private CanvasGroup _bannerGroup;
        private TextMeshProUGUI _bannerTitle, _bannerText;
        private ObjectiveDefinition _shownMain;
        private bool _expanded, _hintShown;
        private float _bannerUntil, _punch;

        private void Awake()
        {
            if (manager == null) manager = FindFirstObjectByType<ObjectiveManager>();
        }

        private void Start()
        {
            if (manager == null)
            {
                Debug.LogError("ObjectiveHudUI: no ObjectiveManager found.", this);
                enabled = false;
                return;
            }
            Build();
            manager.ObjectivesChanged += Refresh;
            manager.ObjectiveCompleted += OnCompleted;
            Refresh();
        }

        private void OnDestroy()
        {
            if (manager == null) return;
            manager.ObjectivesChanged -= Refresh;
            manager.ObjectiveCompleted -= OnCompleted;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame)
            {
                _expanded = !_expanded;
                Refresh();
            }

            // Tip after a while
            if (_shownMain != null && !_hintShown && !string.IsNullOrWhiteSpace(_shownMain.Hint)
                && Time.time - manager.GetActiveSince(_shownMain) >= _shownMain.HintDelaySeconds)
            {
                _hintShown = true;
                _hint.text = tipPrefix + _shownMain.Hint;
                _hint.gameObject.SetActive(true);
            }

            // Banner fade and panel punch
            if (_bannerGroup.gameObject.activeSelf)
            {
                float left = _bannerUntil - Time.unscaledTime;
                if (left <= 0f) _bannerGroup.gameObject.SetActive(false);
                else _bannerGroup.alpha = Mathf.Clamp01(left / 0.5f);
            }
            if (_punch > 0f)
            {
                _punch = Mathf.MoveTowards(_punch, 0f, 3f * Time.unscaledDeltaTime);
                _panel.localScale = Vector3.one * (1f + _punch * 0.06f);
            }
        }

        private void OnCompleted(ObjectiveDefinition def)
        {
            _bannerTitle.text = bannerTitle;
            _bannerText.text = def.CompletionMessage;
            _bannerText.gameObject.SetActive(!string.IsNullOrWhiteSpace(def.CompletionMessage));
            _bannerUntil = Time.unscaledTime + bannerSeconds;
            _bannerGroup.alpha = 1f;
            _bannerGroup.gameObject.SetActive(true);
        }

        private void Refresh()
        {
            ObjectiveDefinition main = manager.CurrentMain;
            if (main != _shownMain)
            {
                _shownMain = main;
                _hintShown = false;
                _hint.gameObject.SetActive(false);
                _punch = 1f;
            }

            _title.text = main != null ? main.Title : (manager.AllDone ? manager.FinishedMessage : waitingText);

            // Steps of the main objective + active bonus goals
            _sb.Clear();
            if (main != null)
            {
                if (!string.IsNullOrWhiteSpace(main.Description))
                    _sb.Append("<color=#B8B8B8>").Append(main.Description).Append("</color>\n");
                foreach (ObjectiveRequirement req in main.Requirements)
                    AppendStep(_sb, req);
            }
            AppendActiveBonusGoals(_sb);
            _steps.text = _sb.ToString().TrimEnd('\n');
            _steps.gameObject.SetActive(_steps.text.Length > 0);

            // Expanded list (Tab)
            _extra.gameObject.SetActive(_expanded);
            if (_expanded)
            {
                _sb.Clear();
                _sb.Append("<color=#FFD966><b>").Append(expandedHeader).Append("</b></color>\n");
                var all = manager.AllObjectives;
                if (all != null)
                {
                    foreach (ObjectiveDefinition def in all)
                    {
                        if (def == null) continue;
                        ObjectiveState state = manager.GetState(def);
                        if (state == ObjectiveState.Locked) continue;
                        string label = def.Optional ? bonusPrefix + def.Title : def.Title;
                        _sb.Append(state == ObjectiveState.Completed ? "<color=#7BE0A0>[x] " : "[ ] ").Append(label);
                        if (state == ObjectiveState.Completed) _sb.Append("</color>");
                        _sb.Append('\n');
                    }
                }
                _extra.text = _sb.ToString().TrimEnd('\n');
            }
            _footer.text = _expanded ? string.Empty : expandHint;
            _footer.gameObject.SetActive(!_expanded);
            LayoutRebuilder.MarkLayoutForRebuild(_panel);
        }

        private void AppendStep(StringBuilder sb, ObjectiveRequirement req)
        {
            bool met = manager.IsRequirementMet(req);
            string label = req.GetLabel(manager.Zones);
            if (req.Target > 1) label += " (" + manager.GetRequirementProgress(req) + "/" + req.Target + ")";
            sb.Append(met ? "<color=#7BE0A0>[x] " + label + "</color>" : "[ ] " + label).Append('\n');
        }

        // Adds the active optional (bonus) objectives, one short line each.
        private void AppendActiveBonusGoals(StringBuilder sb)
        {
            var all = manager.AllObjectives;
            if (all == null || _expanded) return;
            foreach (ObjectiveDefinition def in all)
            {
                if (def == null || !def.Optional || manager.GetState(def) != ObjectiveState.Active) continue;
                sb.Append("<color=#FFD966>").Append(bonusPrefix).Append(def.Title).Append("</color>\n");
            }
        }

        private void Build()
        {
            Canvas canvas = UiKit.CreateCanvas(transform, "ObjectiveCanvas", sortingOrder);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;

            Image panel = UiKit.CreatePanel(canvas.transform, "Panel", new Color(0f, 0f, 0f, 0.55f), true, false);
            _panel = panel.rectTransform;
            UiKit.Place(_panel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -36f), new Vector2(500f, 100f));
            UiKit.AddVLayout(panel.gameObject, 6f, 0, TextAnchor.UpperLeft, true).padding = new RectOffset(22, 22, 16, 16);
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _header = UiKit.CreateText(panel.transform, "Header", headerText, 22, accentColor, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            _title = UiKit.CreateText(panel.transform, "Title", "", 30, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            _steps = UiKit.CreateText(panel.transform, "Steps", "", 24, Color.white, TextAlignmentOptions.TopLeft);
            _hint = UiKit.CreateText(panel.transform, "Hint", "", 22, dimColor, TextAlignmentOptions.TopLeft, FontStyles.Italic);
            _extra = UiKit.CreateText(panel.transform, "Extra", "", 22, Color.white, TextAlignmentOptions.TopLeft);
            _footer = UiKit.CreateText(panel.transform, "Footer", expandHint, 17, dimColor, TextAlignmentOptions.TopRight);
            _hint.gameObject.SetActive(false);
            _extra.gameObject.SetActive(false);

            // Banner when a goal is completed
            Image banner = UiKit.CreatePanel(canvas.transform, "Banner", new Color(0f, 0f, 0f, 0.7f), true, false);
            UiKit.Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(100f, 60f));
            UiKit.AddVLayout(banner.gameObject, 2f, 0, TextAnchor.MiddleCenter, false).padding = new RectOffset(44, 44, 16, 16);
            var bannerFitter = banner.gameObject.AddComponent<ContentSizeFitter>();
            bannerFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            bannerFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _bannerTitle = UiKit.CreateText(banner.transform, "Title", "", 30, doneColor, TextAlignmentOptions.Center, FontStyles.Bold);
            _bannerTitle.textWrappingMode = TextWrappingModes.NoWrap;
            _bannerText = UiKit.CreateText(banner.transform, "Text", "", 24, Color.white, TextAlignmentOptions.Center);
            _bannerText.textWrappingMode = TextWrappingModes.NoWrap;
            _bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            banner.gameObject.SetActive(false);
        }
    }
}
