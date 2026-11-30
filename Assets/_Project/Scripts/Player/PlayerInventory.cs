using System;
using UnityEngine;
using SchoolEscape.Player;

namespace SchoolEscape.Inventory {
    /// <summary>
    /// Hotbar-style inventory. Slots 1..N, select with number keys or scroll wheel.
    /// Knows nothing about puzzles or doors. Place on the Player root.
    /// </summary>
    public sealed class PlayerInventory : MonoBehaviour {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerControlLock controlLock;
        [SerializeField, Range(1, 9)] private int slotCount = 5;
        [SerializeField] private bool selectWithScrollWheel = true;

        private ItemDefinition[] _items;
        private int[] _counts;
        private int _selected;

        /// <summary>Raised on any change (add, remove, selection).</summary>
        public event Action Changed;
        public event Action<ItemDefinition, int> ItemAdded;

        private void Init() {
            if (_items != null) return;
            _items = new ItemDefinition[slotCount];
            _counts = new int[slotCount];
        }

        private void Awake() {
            Init();
            if (input == null) Debug.LogWarning("PlayerInventory: no PlayerInputReader assigned; hotbar keys will not work.", this);
        }

        public int SlotCount { get { Init(); return _items.Length; } }
        public int SelectedIndex => _selected;
        public ItemDefinition SelectedItem { get { Init(); return _items[_selected]; } }
        public ItemDefinition GetItem(int slot) { Init(); return _items[slot]; }
        public int GetCount(int slot) { Init(); return _counts[slot]; }

        public int CountOf(string itemId) {
            Init();
            int total = 0;
            for (int i = 0; i < _items.Length; i++)
                if (_items[i] != null && _items[i].ItemId == itemId) total += _counts[i];
            return total;
        }

        public bool HasItem(string itemId, int amount = 1) => CountOf(itemId) >= amount;
        public bool IsHolding(string itemId) => SelectedItem != null && SelectedItem.ItemId == itemId;

        public bool CanAdd(ItemDefinition item, int amount, out string reason) {
            Init();
            reason = null;
            if (item == null) { reason = "Dit voorwerp bestaat niet."; return false; }
            amount = Mathf.Max(1, amount);

            if (!item.CanStack) {
                if (!item.AllowDuplicates && (amount > 1 || CountOf(item.ItemId) > 0)) { reason = "Je hebt dit voorwerp al."; return false; }
                if (EmptySlots() < amount) { reason = "Je zakken zitten vol."; return false; }
                return true;
            }

            int space = 0;
            for (int i = 0; i < _items.Length; i++) {
                if (_items[i] == null) space += item.MaxStack;
                else if (_items[i].ItemId == item.ItemId) space += item.MaxStack - _counts[i];
            }
            if (space < amount) { reason = "Je zakken zitten vol."; return false; }
            return true;
        }

        public bool TryAddItem(ItemDefinition item, int amount, out string failReason) {
            if (!CanAdd(item, amount, out failReason)) return false;

            amount = Mathf.Max(1, amount);
            int remaining = amount;
            int firstSlot = -1;

            if (item.CanStack) {
                for (int i = 0; i < _items.Length && remaining > 0; i++) {
                    if (_items[i] == null || _items[i].ItemId != item.ItemId || _counts[i] >= item.MaxStack) continue;
                    int add = Mathf.Min(item.MaxStack - _counts[i], remaining);
                    _counts[i] += add;
                    remaining -= add;
                    if (firstSlot < 0) firstSlot = i;
                }
            }

            while (remaining > 0) {
                int slot = FirstEmptySlot();
                int put = item.CanStack ? Mathf.Min(item.MaxStack, remaining) : 1;
                _items[slot] = item;
                _counts[slot] = put;
                remaining -= put;
                if (firstSlot < 0) firstSlot = slot;
            }

            // Pick up into an empty hand: select the new item automatically.
            if (_items[_selected] == null) _selected = firstSlot;

            ItemAdded?.Invoke(item, amount);
            Changed?.Invoke();
            return true;
        }

        public bool RemoveItem(string itemId, int amount = 1) {
            Init();
            if (CountOf(itemId) < amount) return false;

            int remaining = amount;
            for (int i = _items.Length - 1; i >= 0 && remaining > 0; i--) {
                if (_items[i] == null || _items[i].ItemId != itemId) continue;
                int take = Mathf.Min(_counts[i], remaining);
                _counts[i] -= take;
                remaining -= take;
                if (_counts[i] <= 0) { _items[i] = null; _counts[i] = 0; }
            }
            Changed?.Invoke();
            return true;
        }

        public void SelectSlot(int slot) {
            Init();
            slot = Mathf.Clamp(slot, 0, _items.Length - 1);
            if (slot == _selected) return;
            _selected = slot;
            Changed?.Invoke();
        }

        private void Update() {
            if (input == null || (controlLock != null && controlLock.IsLocked)) return;

            int n = SlotCount;
            int key = input.HotbarKeyPressedIndex();
            if (key >= 0 && key < n) { SelectSlot(key); return; }

            if (!selectWithScrollWheel) return;
            float scroll = input.ScrollY;
            if (scroll > 0.01f) SelectSlot((_selected - 1 + n) % n);
            else if (scroll < -0.01f) SelectSlot((_selected + 1) % n);
        }

        private int EmptySlots() {
            int c = 0;
            for (int i = 0; i < _items.Length; i++) if (_items[i] == null) c++;
            return c;
        }

        private int FirstEmptySlot() {
            for (int i = 0; i < _items.Length; i++) if (_items[i] == null) return i;
            return -1;
        }
    }
}