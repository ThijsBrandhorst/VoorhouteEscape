using UnityEngine;
using UnityEngine.Events;
using SchoolEscape.Interaction;

namespace SchoolEscape.Inventory
{
    /// <summary>
    /// An item lying in the world. Press E to put it in the hotbar.
    /// Put it on any object with a collider, or let an ItemSpawner create it.
    /// </summary>
    [AddComponentMenu("School Escape/Item Pickup")]
    public sealed class ItemPickup : InteractableBase
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private AudioClip pickupSound;
        [SerializeField] private bool destroyOnPickup = true;

        [Header("Idle animation (0 = off)")]
        [SerializeField, Min(0f)] private float spinDegreesPerSecond = 60f;
        [SerializeField, Min(0f)] private float bobHeight = 0.05f;
        [SerializeField, Min(0.1f)] private float bobSpeed = 2f;

        [SerializeField] private UnityEvent onPickedUp;

        private Vector3 _startPosition;

        public ItemDefinition Item => item;

        private void Awake() => _startPosition = transform.position;

        public void Initialize(ItemDefinition newItem, int newAmount)
        {
            item = newItem;
            amount = Mathf.Max(1, newAmount);
            _startPosition = transform.position;
        }

        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && item != null;

        public override string GetPrompt(PlayerInteractor interactor)
        {
            if (item == null) return "Geen voorwerp ingesteld";
            return string.IsNullOrEmpty(prompt) ? item.DisplayName + " oppakken" : prompt;
        }

        public override void Interact(PlayerInteractor interactor)
        {
            PlayerInventory inventory = interactor.Inventory;
            if (inventory == null)
            {
                Debug.LogError("ItemPickup: the player has no PlayerInventory.", this);
                return;
            }
            if (!inventory.TryAddItem(item, amount, out string reason))
            {
                interactor.ShowFeedback(reason);
                return;
            }

            interactor.ShowFeedback("Opgepakt: " + item.DisplayName);
            if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
            onPickedUp?.Invoke();

            if (destroyOnPickup) Destroy(gameObject);
            else gameObject.SetActive(false);
        }

        private void Update()
        {
            if (spinDegreesPerSecond <= 0f && bobHeight <= 0f) return;
            if (spinDegreesPerSecond > 0f) transform.Rotate(Vector3.up, spinDegreesPerSecond * Time.deltaTime, Space.World);
            if (bobHeight > 0f)
            {
                Vector3 p = _startPosition;
                p.y += Mathf.Sin(Time.time * bobSpeed) * bobHeight;
                transform.position = p;
            }
        }
    }
}
