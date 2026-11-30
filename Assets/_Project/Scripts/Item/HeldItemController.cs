using UnityEngine;
using SchoolEscape.Player;

namespace SchoolEscape.Inventory
{
    /// <summary>
    /// Shows the selected hotbar item in the player's hand (the hand socket on your arm model)
    /// and hides the arm while the player controls are locked (puzzle, pause menu).
    /// Put on the "ViewModel" object under the Main Camera.
    /// </summary>
    public sealed class HeldItemController : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerControlLock controlLock;
        [Tooltip("The whole arm model (parent of the hand bones). Hidden while a menu/puzzle is open.")]
        [SerializeField] private GameObject handsRoot;
        [Tooltip("Empty object parented to the palm/hand bone. Held items are attached here.")]
        [SerializeField] private Transform handSocket;
        [Tooltip("Optional: plays a small 'raise' animation when the held item changes.")]
        [SerializeField] private ViewModelMotion motion;
        [Tooltip("Show the empty arm when no item is selected.")]
        [SerializeField] private bool showHandsWhenEmpty = true;

        private ItemDefinition _current;
        private GameObject _instance;

        private void OnEnable()
        {
            if (inventory == null) { Debug.LogError("HeldItemController: inventory is not assigned.", this); return; }
            inventory.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.Changed -= Refresh;
        }

        private void Refresh()
        {
            ItemDefinition selected = inventory.SelectedItem;
            if (selected == _current && (selected == null || _instance != null)) return;

            if (_instance != null) Destroy(_instance);
            _instance = null;
            _current = selected;
            if (selected == null) return;

            Transform parent = handSocket != null ? handSocket : transform;
            _instance = selected.HeldPrefab != null
                ? Instantiate(selected.HeldPrefab)
                : ItemPlaceholder.Create(selected, 0.15f, false);
            _instance.name = "Held_" + selected.ItemId;

            foreach (Collider c in _instance.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (Rigidbody rb in _instance.GetComponentsInChildren<Rigidbody>()) rb.isKinematic = true;

            Transform t = _instance.transform;
            t.SetParent(parent, false);
            t.localPosition = selected.HeldLocalPosition;
            t.localEulerAngles = selected.HeldLocalEuler;
            t.localScale = selected.HeldLocalScale == Vector3.zero ? Vector3.one : selected.HeldLocalScale;

            if (motion != null) motion.PlayDip();
        }

        private void Update()
        {
            if (handsRoot == null) return;
            bool locked = controlLock != null && controlLock.IsLocked;
            handsRoot.SetActive(!locked && (showHandsWhenEmpty || _current != null));
        }

#if UNITY_EDITOR
        [ContextMenu("Copy Current Held Pose To Item (use in Play Mode)")]
        private void CopyPoseToItem()
        {
            if (_current == null || _instance == null)
            {
                Debug.LogWarning("Select a hotbar item first (Play Mode).", this);
                return;
            }
            Transform t = _instance.transform;
            _current.EditorSetHeldPose(t.localPosition, t.localEulerAngles, t.localScale);
            UnityEditor.EditorUtility.SetDirty(_current);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"Saved held pose of '{_current.DisplayName}'.", _current);
        }
#endif
    }
}
