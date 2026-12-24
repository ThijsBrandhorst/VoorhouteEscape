using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using SchoolEscape.Audio;
using SchoolEscape.Player;
using SchoolEscape.Puzzles;
using SchoolEscape.World;

namespace SchoolEscape.UI {
    /// <summary>
    /// Number keypad screen used by KeypadStation and KeypadRequirement.
    /// Type with the keyboard (0-9, Backspace, Esc) or click the buttons. Place on "GameSystems".
    /// </summary>
    public sealed class KeypadWindow : MonoBehaviour {
        [SerializeField] private PlayerControlLock controlLock;
        [SerializeField] private int sortingOrder = 60;

        private readonly StringBuilder _entry = new StringBuilder(8);
        private Canvas _canvas;
        private TextMeshProUGUI _title, _display, _feedback;
        private UiPalette _p;
        private ICodeTarget _target;
        private bool _busy;

        public bool IsOpen { get; private set; }

        private void Awake() {
            if (controlLock == null) controlLock = FindFirstObjectByType<PlayerControlLock>();
            UiKit.EnsureEventSystem();
            _p = UiPalettes.For(PuzzleSkin.Keypad);
            Build();
            _canvas.gameObject.SetActive(false);
        }

        public void Show(ICodeTarget target) {
            if (IsOpen || target == null) return;
            _target = target;
            _entry.Clear();
            _busy = false;
            _title.text = target.CodeTitle;
            _feedback.text = string.Empty;
            _display.color = _p.Text;
            UpdateDisplay();
            _canvas.gameObject.SetActive(true);
            IsOpen = true;
            if (controlLock != null) controlLock.AddLock(this);
        }

        public void Close() {
            if (!IsOpen) return;
            StopAllCoroutines();
            IsOpen = false;
            _canvas.gameObject.SetActive(false);
            if (controlLock != null) controlLock.RemoveLock(this);
        }

        private void Update() {
            if (!IsOpen) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (_busy) return;

            for (int d = 0; d < 10; d++) {
                Key top = d == 0 ? Key.Digit0 : (Key)((int)Key.Digit1 + d - 1);
                Key pad = (Key)((int)Key.Numpad0 + d);
                if (kb[top].wasPressedThisFrame || kb[pad].wasPressedThisFrame) { AddDigit((char)('0' + d)); break; }
            }
            if (kb.backspaceKey.wasPressedThisFrame) Backspace();
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Submit();
        }

        private void AddDigit(char c) {
            if (_busy || _entry.Length >= _target.CodeLength) return;
            _entry.Append(c);
            AudioManager.Play(SoundId.KeypadPress);
            UpdateDisplay();
            if (_entry.Length == _target.CodeLength) Submit();
        }

        private void Backspace() {
            if (_busy || _entry.Length == 0) return;
            _entry.Length--;
            UpdateDisplay();
        }

        private void ClearEntry() {
            if (_busy) return;
            _entry.Clear();
            UpdateDisplay();
        }

        private void Submit() {
            if (_busy || _entry.Length == 0) return;
            StartCoroutine(SubmitRoutine());
        }

        private IEnumerator SubmitRoutine() {
            _busy = true;
            yield return new WaitForSecondsRealtime(0.15f);

            if (_target.TrySubmitCode(_entry.ToString())) {
                AudioManager.Play(SoundId.KeypadCorrect);
                _display.color = _p.Good;
                _feedback.text = "Code correct!";
                _feedback.color = _p.Good;
                yield return new WaitForSecondsRealtime(0.7f);
                _busy = false;
                Close();
                yield break;
            }

            AudioManager.Play(SoundId.KeypadWrong);
            _display.color = _p.Bad;
            _feedback.text = "Verkeerde code.";
            _feedback.color = _p.Bad;
            yield return new WaitForSecondsRealtime(0.7f);
            _entry.Clear();
            _display.color = _p.Text;
            _feedback.text = string.Empty;
            UpdateDisplay();
            _busy = false;
        }

        private void UpdateDisplay() {
            var sb = new StringBuilder();
            int length = _target != null ? _target.CodeLength : 4;
            for (int i = 0; i < length; i++) {
                sb.Append(i < _entry.Length ? _entry[i] : '_');
                if (i < length - 1) sb.Append(' ');
            }
            _display.text = sb.ToString();
        }

        private void Build() {
            _canvas = UiKit.CreateCanvas(transform, "KeypadCanvas", sortingOrder);
            Image overlay = UiKit.CreatePanel(_canvas.transform, "Overlay", new Color(0, 0, 0, 0.72f), false);
            UiKit.Stretch(overlay.rectTransform);

            Image window = UiKit.CreatePanel(overlay.transform, "Window", _p.Window);
            UiKit.Place(window.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 900));
            UiKit.AddVLayout(window.gameObject, 14, 40, TextAnchor.UpperCenter, true);

            _title = UiKit.CreateText(window.transform, "Title", "CODESLOT", 44, _p.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            UiKit.AddLayout(_title, prefH: 64);

            Image displayBg = UiKit.CreatePanel(window.transform, "Display", _p.InputBg);
            UiKit.AddLayout(displayBg, prefH: 110);
            _display = UiKit.CreateText(displayBg.transform, "Digits", "", 72, _p.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UiKit.Stretch(_display.rectTransform);

            _feedback = UiKit.CreateText(window.transform, "Feedback", "", 30, _p.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            UiKit.AddLayout(_feedback, prefH: 44);

            RectTransform gridRect = UiKit.CreateRect("Grid", window.transform);
            UiKit.AddLayout(gridRect, prefH: 482);
            var grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(166, 110);
            grid.spacing = new Vector2(14, 14);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;

            for (int n = 1; n <= 9; n++) {
                char c = (char)('0' + n);
                AddButton(gridRect, c.ToString(), () => AddDigit(c));
            }
            AddButton(gridRect, "WIS", ClearEntry);
            AddButton(gridRect, "0", () => AddDigit('0'));
            AddButton(gridRect, "OK", Submit);

            Button close = UiKit.CreateButton(window.transform, "Close", "X", 30, _p.Panel, _p.Text);
            close.transform.SetParent(window.transform, false);
            close.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -16), new Vector2(56, 56));
            close.onClick.AddListener(Close);
        }

        private void AddButton(Transform parent, string label, UnityEngine.Events.UnityAction action) {
            Button b = UiKit.CreateButton(parent, "Key" + label, label, 46, _p.Panel, _p.Text);
            b.onClick.RemoveAllListeners(); // digits sound like keypad presses, other keys like normal clicks
            b.onClick.AddListener(action);
            if (label.Length != 1 || !char.IsDigit(label[0])) b.onClick.AddListener(() => AudioManager.Play(SoundId.UiClick));
        }
    }
}