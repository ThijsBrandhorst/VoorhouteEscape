using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SchoolEscape.UI {
    /// <summary>Full-screen fade to black and a dialogue box for the caught sequence. Place on "StealthSystems".</summary>
    public sealed class CaughtScreenUI : MonoBehaviour {
        [SerializeField] private int sortingOrder = 200;

        private CanvasGroup _fade;
        private GameObject _dialogueRoot;
        private TextMeshProUGUI _speaker, _text;

        private void Awake() => Build();

        public IEnumerator Fade(float targetAlpha, float seconds) {
            float start = _fade.alpha;
            float t = 0f;
            while (t < seconds) {
                t += Time.unscaledDeltaTime;
                _fade.alpha = Mathf.Lerp(start, targetAlpha, t / seconds);
                yield return null;
            }
            _fade.alpha = targetAlpha;
        }

        public void ShowDialogue(string speaker, string text) {
            _speaker.text = speaker;
            _text.text = text;
            _dialogueRoot.SetActive(true);
        }

        public void HideDialogue() => _dialogueRoot.SetActive(false);

        private void Build() {
            Canvas canvas = UiKit.CreateCanvas(transform, "CaughtCanvas", sortingOrder);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;

            Image black = UiKit.CreatePanel(canvas.transform, "Fade", Color.black, false, false);
            UiKit.Stretch(black.rectTransform);
            _fade = black.gameObject.AddComponent<CanvasGroup>();
            _fade.alpha = 0f;
            _fade.blocksRaycasts = false;

            Image panel = UiKit.CreatePanel(canvas.transform, "Dialogue", new Color(0f, 0f, 0f, 0.75f), true, false);
            UiKit.Place(panel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1200f, 220f));
            _dialogueRoot = panel.gameObject;

            _speaker = UiKit.CreateText(panel.transform, "Speaker", "", 30, new Color(1f, 0.85f, 0.4f), TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UiKit.SetRect(_speaker.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(36f, -56f), new Vector2(-36f, -16f));
            _text = UiKit.CreateText(panel.transform, "Text", "", 38, Color.white, TextAlignmentOptions.TopLeft);
            UiKit.SetRect(_text.rectTransform, Vector2.zero, Vector2.one, new Vector2(36f, 16f), new Vector2(-36f, -64f));

            _dialogueRoot.SetActive(false);
        }
    }
}