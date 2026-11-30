using UnityEngine;
using UnityEngine.Events;
using SchoolEscape.Core;
using SchoolEscape.Puzzles;

namespace SchoolEscape.Inventory
{
    /// <summary>
    /// Makes an item appear (or goes straight into the hotbar) when something happens:
    /// a puzzle reward for this item, a GameEventChannel, or a call to Spawn() from any UnityEvent.
    /// Put on an empty object placed where the item should appear.
    /// </summary>
    [AddComponentMenu("School Escape/Item Spawner")]
    public sealed class ItemSpawner : MonoBehaviour
    {
        public enum DeliveryMode { SpawnInWorld, GiveToInventory }

        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private DeliveryMode delivery = DeliveryMode.SpawnInWorld;
        [Tooltip("Where the item appears. Empty = this object's position.")]
        [SerializeField] private Transform spawnPoint;

        [Header("Triggers (use any)")]
        [Tooltip("Spawn when a puzzle grants an Inventory Item reward whose Target Id equals this item's ID.")]
        [SerializeField] private bool spawnOnPuzzleReward = true;
        [Tooltip("Optional: spawn when this channel is raised (e.g. a vault door opening).")]
        [SerializeField] private GameEventChannel triggerChannel;
        [SerializeField] private bool spawnOnlyOnce = true;

        [SerializeField] private UnityEvent onSpawned;

        private PuzzleManager _manager;
        private PlayerInventory _inventory;
        private bool _done;

        private void OnEnable()
        {
            if (triggerChannel != null) triggerChannel.Raised += Spawn;
            if (spawnOnPuzzleReward)
            {
                if (_manager == null) _manager = FindFirstObjectByType<PuzzleManager>();
                if (_manager != null) _manager.RewardGranted += OnReward;
            }
        }

        private void OnDisable()
        {
            if (triggerChannel != null) triggerChannel.Raised -= Spawn;
            if (_manager != null) _manager.RewardGranted -= OnReward;
        }

        private void OnReward(PuzzleReward reward)
        {
            if (item != null && reward.Kind == PuzzleRewardKind.InventoryItem && reward.TargetId == item.ItemId) Spawn();
        }

        /// <summary>Public so you can call it from any UnityEvent (e.g. PuzzleStation.onPuzzleSolved).</summary>
        public void Spawn()
        {
            if (item == null) { Debug.LogError("ItemSpawner: no item assigned.", this); return; }
            if (_done && spawnOnlyOnce) return;
            _done = true;

            if (delivery == DeliveryMode.GiveToInventory) GiveToPlayer();
            else SpawnInWorld();
            onSpawned?.Invoke();
        }

        private void SpawnInWorld()
        {
            Transform point = spawnPoint != null ? spawnPoint : transform;
            GameObject go = item.WorldPrefab != null
                ? Instantiate(item.WorldPrefab)
                : ItemPlaceholder.Create(item, 0.25f, true);
            go.transform.SetPositionAndRotation(point.position, point.rotation);

            if (go.GetComponentInChildren<Collider>() == null) go.AddComponent<BoxCollider>();
            if (!go.TryGetComponent(out ItemPickup pickup)) pickup = go.AddComponent<ItemPickup>();
            pickup.Initialize(item, amount);
        }

        private void GiveToPlayer()
        {
            if (_inventory == null) _inventory = FindFirstObjectByType<PlayerInventory>();
            if (_inventory == null) { Debug.LogError("ItemSpawner: no PlayerInventory in the scene.", this); return; }
            if (!_inventory.TryAddItem(item, amount, out string reason)) Debug.LogWarning("ItemSpawner: could not add item: " + reason, this);
        }
    }
}
