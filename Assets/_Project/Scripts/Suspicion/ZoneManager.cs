using System;
using System.Collections.Generic;
using UnityEngine;

namespace SchoolEscape.Stealth
{
    /// <summary>
    /// Registry of all SchoolZones and tracker of which zones the player is in.
    /// One per scene (not a singleton). Place on the "StealthSystems" object.
    /// </summary>
    [AddComponentMenu("School Escape/Stealth/Zone Manager")]
    public sealed class ZoneManager : MonoBehaviour
    {
        private readonly List<SchoolZone> _all = new List<SchoolZone>();
        private readonly List<SchoolZone> _playerZones = new List<SchoolZone>();

        public SchoolZone CurrentZone { get; private set; }
        public IReadOnlyList<SchoolZone> AllZones => _all;
        public IReadOnlyList<SchoolZone> PlayerZones => _playerZones;

        public event Action<SchoolZone> ZoneEntered;
        public event Action<SchoolZone> ZoneExited;
        /// <summary>(previous, new). Either can be null.</summary>
        public event Action<SchoolZone, SchoolZone> CurrentZoneChanged;

        public void Register(SchoolZone zone)
        {
            if (!_all.Contains(zone)) _all.Add(zone);
        }

        public void Unregister(SchoolZone zone)
        {
            _all.Remove(zone);
            if (_playerZones.Remove(zone)) UpdateCurrent();
        }

        public void NotifyPlayerEntered(SchoolZone zone)
        {
            if (_playerZones.Contains(zone)) return;
            _playerZones.Add(zone);
            UpdateCurrent();
            ZoneEntered?.Invoke(zone);
        }

        public void NotifyPlayerExited(SchoolZone zone)
        {
            if (!_playerZones.Remove(zone)) return;
            UpdateCurrent();
            ZoneExited?.Invoke(zone);
        }

        public bool IsPlayerIn(string zoneId)
        {
            for (int i = 0; i < _playerZones.Count; i++)
                if (_playerZones[i].ZoneId == zoneId) return true;
            return false;
        }

        public SchoolZone FindZone(string zoneId)
        {
            for (int i = 0; i < _all.Count; i++)
                if (_all[i].ZoneId == zoneId) return _all[i];
            return null;
        }

        /// <summary>The winning zone at a world position (used by the supervisor in later phases), or null.</summary>
        public SchoolZone GetZoneAt(Vector3 position)
        {
            SchoolZone best = null;
            for (int i = 0; i < _all.Count; i++)
            {
                SchoolZone z = _all[i];
                if (!z.isActiveAndEnabled || !z.ContainsPoint(position)) continue;
                if (best == null || z.Priority > best.Priority) best = z;
            }
            return best;
        }

        // Highest priority wins; on equal priority the zone entered last wins (later in the list).
        private void UpdateCurrent()
        {
            SchoolZone best = null;
            for (int i = 0; i < _playerZones.Count; i++)
                if (best == null || _playerZones[i].Priority >= best.Priority) best = _playerZones[i];

            if (best == CurrentZone) return;
            SchoolZone previous = CurrentZone;
            CurrentZone = best;
            CurrentZoneChanged?.Invoke(previous, best);
        }
    }
}
