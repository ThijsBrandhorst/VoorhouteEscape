using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SchoolEscape.Inventory;
using SchoolEscape.Player;

namespace SchoolEscape.UI
{
    /// <summary>Bottom-of-screen hotbar showing the inventory slots. Place on "GameSystems".</summary>
    public sealed class HotbarUI : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerControlLock controlLock;
        [SerializeField] private int sortingOrder = 20;
        [SerializeField, Min(48f)] private float slotSize = 96f;
        [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Color selectedColor = new Color(0.98f, 0.78f, 0.25f, 0.95f);
        [SerializeField, Min(0.5f)] private float nameSeconds = 2f;

        private Canvas _canvas;
        private Image[] _slotBg, _icons;
        private TMP_Text[] _names, _counts;
        private TMP_Text _selectedLabel;
        private float _labelUntil;
        private int _lastSelected = -1;
        private string _lastItemId = string.Empty;

        private void Awake()
        {
            if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
            if (controlLock == null) controlLock = FindFirstObjectByType<PlayerControlLock>();
        }

        private void Start()
        {
            if (inventory == null) { Debug.LogError("HotbarUI: no PlayerInventory found.", this); enabled = false; return; }
            Build(inventory.SlotCount);
            inventory.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.Changed -= Refresh;
        }

        private void Update()
        {
            _canvas.enabled = controlLock == null || !controlLock.IsLocked;
            if (_labelUntil > 0f)
            {
                float left = _labelUntil - Time.unscaledTime;
                _selectedLabel.alpha = Mathf.Clamp01(left / 0.5f);
                if (left <= 0f) _labelUntil = 0f;
            }
        }

        private void Refresh()
        {
            for (int i = 0; i < _slotBg.Length; i++)
            {
                ItemDefinition item = inventory.GetItem(i);
                int count = inventory.GetCount(i);
                bool selected = i == inventory.SelectedIndex;

                _slotBg[i].color = selected ? selectedColor : normalColor;
                _slotBg[i].rectTransform.localScale = Vector3.one * (selected ? 1.1f : 1f);

                bool hasIcon = item != null && item.Icon != null;
                _icons[i].gameObject.SetActive(hasIcon);
                if (hasIcon) _icons[i].sprite = item.Icon;
                _names[i].gameObject.SetActive(item != null && !hasIcon);
                if (item != null && !hasIcon) _names[i].text = item.DisplayName;
                _counts[i].text = count > 1 ? count.ToString() : string.Empty;
            }

            ItemDefinition current = inventory.SelectedItem;
            string id = current != null ? current.ItemId : string.Empty;
            if (inventory.SelectedIndex != _lastSelected || id != _lastItemId)
            {
                _lastSelected = inventory.SelectedIndex;
                _lastItemId = id;
                _selectedLabel.text = current != null ? current.DisplayName : string.Empty;
                _selectedLabel.alpha = 1f;
                _labelUntil = current != null ? Time.unscaledTime + nameSeconds : 0f;
            }
        }

        private void Build(int count)
        {
            _canvas = UiKit.CreateCanvas(transform, "HotbarCanvas", sortingOrder);
            _canvas.GetComponent<GraphicRaycaster>().enabled = false;

            const float gap = 10f;
            RectTransform bar = UiKit.CreateRect("Hotbar", _canvas.transform);
            UiKit.Place(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f),
                new Vector2(count * slotSize + (count - 1) * gap, slotSize));
            UiKit.AddHLayout(bar.gameObject, gap, 0, TextAnchor.MiddleCenter);

            _slotBg = new Image[count];
            _icons = new Image[count];
            _names = new TMP_Text[count];
            _counts = new TMP_Text[count];

            for (int i = 0; i < count; i++)
            {
                Image bg = UiKit.CreatePanel(bar, "Slot" + (i + 1), normalColor, true, false);
                UiKit.AddLayout(bg, prefW: slotSize, prefH: slotSize);
                _slotBg[i] = bg;

                Image icon = UiKit.CreatePanel(bg.transform, "Icon", Color.white, false, false);
                icon.preserveAspect = true;
                UiKit.Stretch(icon.rectTransform, 14, 14, 14, 14);
                _icons[i] = icon;

                TextMeshProUGUI nameText = UiKit.CreateText(bg.transform, "Name", "", 18, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
                nameText.enableAutoSizing = true;
                nameText.fontSizeMin = 12;
                nameText.fontSizeMax = 20;
                UiKit.Stretch(nameText.rectTransform, 6, 6, 6, 6);
                _names[i] = nameText;

                TextMeshProUGUI number = UiKit.CreateText(bg.transform, "Number", (i + 1).ToString(), 20, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.TopLeft, FontStyles.Bold);
                UiKit.Stretch(number.rectTransform, 8, 4, 4, 4);

                TextMeshProUGUI countText = UiKit.CreateText(bg.transform, "Count", "", 24, Color.white, TextAlignmentOptions.BottomRight, FontStyles.Bold);
                UiKit.Stretch(countText.rectTransform, 4, 4, 8, 4);
                _counts[i] = countText;
            }

            TextMeshProUGUI label = UiKit.CreateText(_canvas.transform, "SelectedName", "", 32, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiKit.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f + slotSize + 14f), new Vector2(800, 50));
            _selectedLabel = label;
        }
    }
}
