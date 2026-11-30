using UnityEngine;

namespace SchoolEscape.Inventory
{
    public enum ItemCategory { Key, Tool, Note, Code, Misc }

    /// <summary>
    /// Data for one kind of item (key, hammer, crowbar, note...). Create via
    /// Create > School Escape > Items > Item. Items are identified by ItemId, never by name.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItem", menuName = "School Escape/Items/Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Unique ID, e.g. 'klaslokaal_sleutel'. Defaults to the asset name.")]
        [SerializeField] private string itemId = string.Empty;
        [SerializeField] private string displayName = "Voorwerp";
        [SerializeField, TextArea(2, 4)] private string description = string.Empty;
        [Tooltip("Optional hotbar icon. Without an icon the name is shown in the slot.")]
        [SerializeField] private Sprite icon;
        [SerializeField] private ItemCategory category = ItemCategory.Misc;

        [Header("Rules")]
        [Tooltip("Used up when a lock/door consumes it (keys usually are, tools are not).")]
        [SerializeField] private bool isConsumable;
        [Tooltip("Several of this item fit in one slot.")]
        [SerializeField] private bool canStack;
        [SerializeField, Min(1)] private int maxStack = 1;
        [Tooltip("Allow carrying a second copy of a NON-stackable item.")]
        [SerializeField] private bool allowDuplicates;

        [Header("In the world")]
        [Tooltip("Optional model that appears when the item is spawned. Empty = a coloured placeholder cube.")]
        [SerializeField] private GameObject worldPrefab;
        [SerializeField] private Color placeholderColor = new Color(1f, 0.85f, 0.2f, 1f);

        [Header("In the hand")]
        [Tooltip("Optional model shown in the hand. Empty = a small coloured placeholder cube.")]
        [SerializeField] private GameObject heldPrefab;
        [SerializeField] private Vector3 heldLocalPosition = Vector3.zero;
        [SerializeField] private Vector3 heldLocalEuler = Vector3.zero;
        [SerializeField] private Vector3 heldLocalScale = Vector3.one;

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public ItemCategory Category => category;
        public bool IsConsumable => isConsumable;
        public bool CanStack => canStack;
        public int MaxStack => canStack ? Mathf.Max(1, maxStack) : 1;
        public bool AllowDuplicates => allowDuplicates;
        public GameObject WorldPrefab => worldPrefab;
        public Color PlaceholderColor => placeholderColor;
        public GameObject HeldPrefab => heldPrefab;
        public Vector3 HeldLocalPosition => heldLocalPosition;
        public Vector3 HeldLocalEuler => heldLocalEuler;
        public Vector3 HeldLocalScale => heldLocalScale;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(itemId)) itemId = name;
            if (maxStack < 1) maxStack = 1;
        }

#if UNITY_EDITOR
        public void EditorInitialize(string id, string display, string desc, ItemCategory cat, bool consumable, Color color)
        {
            itemId = id; displayName = display; description = desc; category = cat;
            isConsumable = consumable; placeholderColor = color;
            heldLocalScale = Vector3.one;
        }

        public void EditorSetHeldPose(Vector3 position, Vector3 euler, Vector3 scale)
        {
            heldLocalPosition = position; heldLocalEuler = euler; heldLocalScale = scale;
        }
#endif
    }
}
