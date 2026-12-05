using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace SchoolEscape.Stealth {
    /// <summary>
    /// A room, corridor or area with a security type. Put it on an object with a trigger Collider
    /// (a box that covers the whole room, about 3 m tall) and configure it in the Inspector.
    /// Detects the player entering/leaving once (no repeated events) and reports to the ZoneManager.
    /// </summary>
    [AddComponentMenu("School Escape/Stealth/School Zone")]
    public sealed class SchoolZone : MonoBehaviour {
        [Header("Identity")]
        [Tooltip("Unique ID, e.g. 'staff_room'. Defaults to the object name.")]
        [SerializeField] private string zoneId = string.Empty;
        [Tooltip("Name shown to the player.")]
        [SerializeField] private string displayName = "Naamloos gebied";
        [SerializeField] private ZoneType zoneType = ZoneType.Public;
        [Tooltip("When zones overlap, the highest priority wins. Equal priority: the zone entered last wins. Give a small Safe zone inside a Restricted room a higher priority.")]
        [SerializeField] private int priority;

        [Header("Suspicion")]
        [Tooltip("Multiplies all suspicion gained in this zone (1 = normal, 2 = twice as strict, 0 = none).")]
        [SerializeField, Min(0f)] private float suspicionModifier = 1f;

        [Header("Rules (used by later phases)")]
        [SerializeField] private bool npcsCanEnter = true;
        [SerializeField] private bool hidingAllowed;

        [Header("Feedback")]
        [SerializeField] private bool showEntryMessage = true;
        [Tooltip("Leave empty for the default message of this zone type.")]
        [SerializeField, TextArea(1, 2)] private string entryMessage = string.Empty;
        [SerializeField] private bool showZoneName = true;
        [Tooltip("Seconds before the message may appear again for this zone.")]
        [SerializeField, Min(0f)] private float messageCooldown = 20f;
        [SerializeField] private AudioClip entrySound;
        [Tooltip("Objects that are only active while the player is inside (signs, lights, a red lamp...). They start disabled.")]
        [SerializeField] private GameObject[] activeWhilePlayerInside = Array.Empty<GameObject>();

        [Header("Events")]
        [SerializeField] private UnityEvent onPlayerEntered;
        [SerializeField] private UnityEvent onPlayerExited;

        [Header("Editor")]
        [SerializeField] private bool drawGizmo = true;

        private Collider _collider;
        private ZoneManager _manager;
        private int _insideCount;
        private bool _playerInside;
        private NavMeshObstacle _npcBlocker;

        public string ZoneId => zoneId;
        public string DisplayName => displayName;
        public ZoneType Type => zoneType;
        public int Priority => priority;
        public float SuspicionModifier => suspicionModifier;
        public bool NpcsCanEnter => npcsCanEnter;
        public bool HidingAllowed => hidingAllowed;
        public bool ShowEntryMessage => showEntryMessage;
        public bool ShowZoneName => showZoneName;
        public float MessageCooldown => messageCooldown;
        public AudioClip EntrySound => entrySound;
        public bool IsPlayerInside => _playerInside;

        public string EntryMessage {
            get {
                if (!string.IsNullOrWhiteSpace(entryMessage)) return entryMessage;
                switch (zoneType) {
                    case ZoneType.Restricted: return "LET OP: DIT GEBIED IS NIET TOEGANKELIJK";
                    case ZoneType.HighSupervision: return "LET OP: HIER WORDT TOEZICHT GEHOUDEN";
                    case ZoneType.Safe: return "Hier ben je even veilig.";
                    default: return string.Empty;
                }
            }
        }

        public bool ContainsPoint(Vector3 point)
            => _collider != null && (_collider.ClosestPoint(point) - point).sqrMagnitude < 0.0001f;

        private void Reset() {
            if (!TryGetComponent(out Collider col)) col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            zoneId = gameObject.name;
        }

        private void OnValidate() {
            if (string.IsNullOrWhiteSpace(zoneId)) zoneId = gameObject.name;
        }

        private void Awake() {
            _collider = GetComponent<Collider>();
            if (_collider == null || !_collider.isTrigger)
                Debug.LogWarning($"SchoolZone '{name}' needs a Collider with 'Is Trigger' enabled.", this);
            _manager = FindFirstObjectByType<ZoneManager>();
            if (_manager == null) Debug.LogError($"SchoolZone '{name}': no ZoneManager found in the scene.", this);
            ApplyNpcBlocking();
        }

        /// <summary>Allow or forbid NPCs in this zone during the game (e.g. from a UnityEvent when a door unlocks).</summary>
        public void SetNpcsCanEnter(bool allowed) {
            npcsCanEnter = allowed;
            ApplyNpcBlocking();
        }

        // A forbidden zone carves a hole in the NavMesh at runtime, so supervisors cannot path through or into it.
        // Needs a BoxCollider on this object; the box should cover the doorway as well.
        private void ApplyNpcBlocking() {
            if (!npcsCanEnter && _npcBlocker == null) {
                var box = GetComponent<BoxCollider>();
                if (box == null) {
                    Debug.LogWarning($"SchoolZone '{name}': 'Npcs Can Enter' is off, but blocking needs a BoxCollider on this object.", this);
                    return;
                }
                var go = new GameObject("NpcBlocker");
                go.transform.SetParent(transform, false);
                _npcBlocker = go.AddComponent<NavMeshObstacle>();
                _npcBlocker.shape = NavMeshObstacleShape.Box;
                _npcBlocker.center = box.center;
                _npcBlocker.size = box.size;
                _npcBlocker.carving = true;
                _npcBlocker.carveOnlyStationary = true;
            }
            if (_npcBlocker != null) _npcBlocker.enabled = !npcsCanEnter;
        }

        private void OnEnable() {
            if (_manager != null) _manager.Register(this);
        }

        private void Start() => SetIndicators(false);

        private void OnDisable() {
            if (_playerInside) PlayerLeft();
            _insideCount = 0;
            if (_manager != null) _manager.Unregister(this);
        }

        private void OnTriggerEnter(Collider other) {
            if (other.GetComponentInParent<PlayerStealthTarget>() == null) return;
            _insideCount++;
            if (_insideCount == 1) PlayerEntered();
        }

        private void OnTriggerExit(Collider other) {
            if (other.GetComponentInParent<PlayerStealthTarget>() == null) return;
            _insideCount = Mathf.Max(0, _insideCount - 1);
            if (_insideCount == 0 && _playerInside) PlayerLeft();
        }

        private void PlayerEntered() {
            _playerInside = true;
            SetIndicators(true);
            if (_manager != null) _manager.NotifyPlayerEntered(this);
            onPlayerEntered?.Invoke();
        }

        private void PlayerLeft() {
            _playerInside = false;
            SetIndicators(false);
            if (_manager != null) _manager.NotifyPlayerExited(this);
            onPlayerExited?.Invoke();
        }

        private void SetIndicators(bool active) {
            foreach (GameObject go in activeWhilePlayerInside)
                if (go != null) go.SetActive(active);
        }

        private void OnDrawGizmos() {
            if (!drawGizmo) return;
            Color c;
            switch (zoneType) {
                case ZoneType.Restricted: c = new Color(0.9f, 0.2f, 0.2f); break;
                case ZoneType.HighSupervision: c = new Color(1f, 0.6f, 0.1f); break;
                case ZoneType.Safe: c = new Color(0.2f, 0.8f, 0.4f); break;
                default: c = new Color(0.3f, 0.6f, 1f); break;
            }

            var box = GetComponent<BoxCollider>();
            if (box != null) {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.color = new Color(c.r, c.g, c.b, 0.12f);
                Gizmos.DrawCube(box.center, box.size);
                Gizmos.color = new Color(c.r, c.g, c.b, 0.9f);
                Gizmos.DrawWireCube(box.center, box.size);
                Gizmos.matrix = Matrix4x4.identity;
            } else if (TryGetComponent(out Collider col)) {
                Gizmos.color = new Color(c.r, c.g, c.b, 0.9f);
                Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
            }
        }
    }
}