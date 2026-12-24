using System;
using System.Collections.Generic;
using UnityEngine;
using SchoolEscape.Core;
using SchoolEscape.Inventory;
using SchoolEscape.Puzzles;
using SchoolEscape.Stealth;

namespace SchoolEscape.Objectives
{
    /// <summary>
    /// Runs the objective chain. It listens to puzzles, items, zones, flags and event channels,
    /// activates objectives, completes them and announces everything through events.
    /// Independent of the individual puzzle/door scripts. Place on the "ObjectiveSystems" object.
    /// </summary>
    [AddComponentMenu("School Escape/Objectives/Objective Manager")]
    public sealed class ObjectiveManager : MonoBehaviour
    {
        [SerializeField] private ObjectiveChain chain;
        [Tooltip("Optional. Found automatically when empty.")]
        [SerializeField] private PuzzleManager puzzleManager;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private ZoneManager zoneManager;

        private sealed class Runtime
        {
            public ObjectiveDefinition Definition;
            public ObjectiveState State;
            public float ActiveSince;
        }

        private readonly List<Runtime> _runtimes = new List<Runtime>();
        private readonly Dictionary<ObjectiveDefinition, Runtime> _byDefinition = new Dictionary<ObjectiveDefinition, Runtime>();
        private readonly HashSet<string> _flags = new HashSet<string>();
        private readonly HashSet<string> _visitedZones = new HashSet<string>();
        private readonly HashSet<GameEventChannel> _raised = new HashSet<GameEventChannel>();
        private readonly Dictionary<string, int> _collected = new Dictionary<string, int>();
        private readonly List<KeyValuePair<GameEventChannel, Action>> _watches = new List<KeyValuePair<GameEventChannel, Action>>();
        private bool _evaluating, _dirty, _allDone, _started;

        public ZoneManager Zones => zoneManager;
        public bool AllDone => _allDone;
        public string FinishedMessage => chain != null ? chain.FinishedMessage : string.Empty;

        public event Action<ObjectiveDefinition> ObjectiveActivated;
        public event Action<ObjectiveDefinition> ObjectiveCompleted;
        /// <summary>Raised after anything changed (use it to refresh the UI).</summary>
        public event Action ObjectivesChanged;
        public event Action AllObjectivesCompleted;

        // ---------------------------------------------------------------- Setup

        private void Awake()
        {
            if (puzzleManager == null) puzzleManager = FindFirstObjectByType<PuzzleManager>();
            if (inventory == null) inventory = FindFirstObjectByType<PlayerInventory>();
            if (zoneManager == null) zoneManager = FindFirstObjectByType<ZoneManager>();

            if (chain == null)
            {
                Debug.LogError("ObjectiveManager: no Objective Chain assigned.", this);
                enabled = false;
                return;
            }

            foreach (ObjectiveDefinition def in chain.Objectives)
            {
                if (def == null || _byDefinition.ContainsKey(def)) continue;
                var runtime = new Runtime { Definition = def, State = ObjectiveState.Locked };
                _runtimes.Add(runtime);
                _byDefinition.Add(def, runtime);
            }
        }

        private void OnEnable()
        {
            if (puzzleManager != null)
            {
                puzzleManager.PuzzleCompleted += OnPuzzleCompleted;
                puzzleManager.RewardGranted += OnRewardGranted;
            }
            if (inventory != null) inventory.ItemAdded += OnItemAdded;
            if (zoneManager != null) zoneManager.ZoneEntered += OnZoneEntered;
        }

        private void OnDisable()
        {
            if (puzzleManager != null)
            {
                puzzleManager.PuzzleCompleted -= OnPuzzleCompleted;
                puzzleManager.RewardGranted -= OnRewardGranted;
            }
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
            if (zoneManager != null) zoneManager.ZoneEntered -= OnZoneEntered;
        }

        private void Start()
        {
            _started = true;

            // Event channels used by requirements
            foreach (Runtime r in _runtimes)
            {
                foreach (ObjectiveRequirement req in r.Definition.Requirements)
                {
                    if (req.Type != RequirementType.EventRaised || req.Channel == null) continue;
                    bool known = false;
                    foreach (var w in _watches) if (w.Key == req.Channel) { known = true; break; }
                    if (known) continue;

                    GameEventChannel channel = req.Channel;
                    Action handler = () => OnChannelRaised(channel);
                    channel.Raised += handler;
                    _watches.Add(new KeyValuePair<GameEventChannel, Action>(channel, handler));
                }
            }

            // Items the player already carries count as collected
            if (inventory != null)
            {
                for (int i = 0; i < inventory.SlotCount; i++)
                {
                    ItemDefinition item = inventory.GetItem(i);
                    if (item != null) AddCollected(item.ItemId, inventory.GetCount(i));
                }
            }
            Reevaluate();
        }

        private void OnDestroy()
        {
            foreach (var w in _watches) if (w.Key != null) w.Key.Raised -= w.Value;
            _watches.Clear();
        }

        // ---------------------------------------------------------------- Event handlers

        private void OnPuzzleCompleted(PuzzleDefinition puzzle) => Reevaluate();

        private void OnRewardGranted(PuzzleReward reward)
        {
            if (reward.Kind == PuzzleRewardKind.ProgressionFlag) SetFlag(reward.TargetId);
        }

        private void OnItemAdded(ItemDefinition item, int amount)
        {
            AddCollected(item.ItemId, amount);
            Reevaluate();
        }

        private void OnZoneEntered(SchoolZone zone)
        {
            _visitedZones.Add(zone.ZoneId);
            Reevaluate();
        }

        private void OnChannelRaised(GameEventChannel channel)
        {
            _raised.Add(channel);
            Reevaluate();
        }

        private void AddCollected(string id, int amount)
        {
            _collected.TryGetValue(id, out int current);
            _collected[id] = current + amount;
        }

        // ---------------------------------------------------------------- Public API

        public IReadOnlyList<ObjectiveDefinition> AllObjectives => chain != null ? chain.Objectives : null;

        public ObjectiveState GetState(ObjectiveDefinition def)
            => def != null && _byDefinition.TryGetValue(def, out Runtime r) ? r.State : ObjectiveState.Locked;

        public bool IsCompleted(ObjectiveDefinition def) => GetState(def) == ObjectiveState.Completed;

        public float GetActiveSince(ObjectiveDefinition def)
            => def != null && _byDefinition.TryGetValue(def, out Runtime r) ? r.ActiveSince : 0f;

        /// <summary>The first active main (non-optional) objective, or null.</summary>
        public ObjectiveDefinition CurrentMain
        {
            get
            {
                foreach (Runtime r in _runtimes)
                    if (r.State == ObjectiveState.Active && !r.Definition.Optional) return r.Definition;
                return null;
            }
        }

        public bool IsRequirementMet(ObjectiveRequirement req)
        {
            switch (req.Type)
            {
                case RequirementType.SolvePuzzle:
                    return puzzleManager != null && req.Puzzle != null && puzzleManager.IsCompleted(req.Puzzle.PuzzleId);
                case RequirementType.CollectItem:
                    return req.Item != null && CollectedCount(req.Item.ItemId) >= req.Target;
                case RequirementType.ReachZone:
                    return _visitedZones.Contains(req.ZoneId) || (zoneManager != null && zoneManager.IsPlayerIn(req.ZoneId));
                case RequirementType.ProgressionFlag:
                    return _flags.Contains(req.FlagId);
                case RequirementType.EventRaised:
                    return req.Channel != null && _raised.Contains(req.Channel);
                default:
                    return false;
            }
        }

        /// <summary>Current amount for the "(1/3)" display.</summary>
        public int GetRequirementProgress(ObjectiveRequirement req)
        {
            if (req.Type == RequirementType.CollectItem && req.Item != null)
                return Mathf.Min(CollectedCount(req.Item.ItemId), req.Target);
            return IsRequirementMet(req) ? 1 : 0;
        }

        /// <summary>Complete an objective by hand (objectives without steps). Usable from a UnityEvent.</summary>
        public void CompleteObjective(ObjectiveDefinition def)
        {
            if (def == null || !_byDefinition.TryGetValue(def, out Runtime r)) return;
            if (r.State == ObjectiveState.Completed) return;
            if (r.State == ObjectiveState.Locked)
            {
                Debug.LogWarning($"ObjectiveManager: '{def.Title}' is not active yet, so it cannot be completed.", this);
                return;
            }
            Complete(r);
            Reevaluate();
        }

        /// <summary>Sets a progression flag. Usable from a UnityEvent (type the flag id).</summary>
        public void SetFlag(string flagId)
        {
            if (string.IsNullOrEmpty(flagId) || !_flags.Add(flagId)) return;
            Reevaluate();
        }

        public bool HasFlag(string flagId) => _flags.Contains(flagId);

        /// <summary>For the save system later.</summary>
        public List<string> GetCompletedIds()
        {
            var ids = new List<string>();
            foreach (Runtime r in _runtimes) if (r.State == ObjectiveState.Completed) ids.Add(r.Definition.ObjectiveId);
            return ids;
        }

        public IReadOnlyCollection<string> Flags => _flags;

        // ---------------------------------------------------------------- Evaluation

        private int CollectedCount(string id) => _collected.TryGetValue(id, out int n) ? n : 0;

        private void Reevaluate()
        {
            if (_runtimes.Count == 0) return;
            if (_evaluating) { _dirty = true; return; }
            _evaluating = true;

            bool changed = false;
            for (int pass = 0; pass < 50; pass++)
            {
                bool any = false;

                foreach (Runtime r in _runtimes)
                {
                    if (r.State != ObjectiveState.Locked || !IsUnlocked(r)) continue;
                    r.State = ObjectiveState.Active;
                    r.ActiveSince = Time.time;
                    any = true;
                    ObjectiveActivated?.Invoke(r.Definition);
                }

                foreach (Runtime r in _runtimes)
                {
                    if (r.State != ObjectiveState.Active || !IsSatisfied(r.Definition)) continue;
                    Complete(r);
                    any = true;
                }

                if (!any) break;
                changed = true;
            }

            _evaluating = false;
            if (changed) ObjectivesChanged?.Invoke();
            CheckAllCompleted();

            if (_dirty)
            {
                _dirty = false;
                Reevaluate();
            }
        }

        private bool IsUnlocked(Runtime r)
        {
            foreach (ObjectiveDefinition prerequisite in r.Definition.Prerequisites)
                if (prerequisite != null && !IsCompleted(prerequisite)) return false;

            if (chain.Sequential)
            {
                int index = _runtimes.IndexOf(r);
                for (int j = index - 1; j >= 0; j--)
                {
                    if (_runtimes[j].Definition.Optional) continue;
                    return _runtimes[j].State == ObjectiveState.Completed; // needs the previous main objective
                }
            }
            return true;
        }

        private bool IsSatisfied(ObjectiveDefinition def)
        {
            IReadOnlyList<ObjectiveRequirement> reqs = def.Requirements;
            if (reqs.Count == 0) return false; // manual objective
            bool any = false, all = true;
            foreach (ObjectiveRequirement req in reqs)
            {
                bool met = IsRequirementMet(req);
                any |= met;
                all &= met;
            }
            return def.CompleteWhen == CompletionMode.All ? all : any;
        }

        private void Complete(Runtime r)
        {
            if (r.State == ObjectiveState.Completed) return;
            r.State = ObjectiveState.Completed;
            foreach (GameEventChannel channel in r.Definition.OnCompleteChannels)
                if (channel != null) channel.Raise();
            ObjectiveCompleted?.Invoke(r.Definition);
        }

        private void CheckAllCompleted()
        {
            if (_allDone) return;
            int mains = 0;
            foreach (Runtime r in _runtimes)
            {
                if (r.Definition.Optional) continue;
                mains++;
                if (r.State != ObjectiveState.Completed) return;
            }
            if (mains == 0) return;

            _allDone = true;
            if (chain.AllCompletedChannel != null) chain.AllCompletedChannel.Raise();
            AllObjectivesCompleted?.Invoke();
            ObjectivesChanged?.Invoke();
        }
    }
}
