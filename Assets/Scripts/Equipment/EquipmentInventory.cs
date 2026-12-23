using System;
using System.Collections.Generic;

namespace IslandFishing.Equipment
{
    [Serializable]
    public class EquippedSlotRecord
    {
        public EquipmentCategory category;
        public string equipmentId;
    }

    /// <summary>
    /// Tracks purchased equipment IDs and ensures exactly one item per category is equipped.
    /// </summary>
    public class EquipmentInventory
    {
        private readonly HashSet<string> _ownedIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<EquipmentCategory, string> _equippedByCategory = new Dictionary<EquipmentCategory, string>();

        public IReadOnlyCollection<string> OwnedIds => _ownedIds;

        public bool IsOwned(string equipmentId)
        {
            return !string.IsNullOrEmpty(equipmentId) && _ownedIds.Contains(equipmentId);
        }

        public bool AddOwned(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId))
                return false;

            return _ownedIds.Add(equipmentId);
        }

        public string GetEquippedId(EquipmentCategory category)
        {
            _equippedByCategory.TryGetValue(category, out string id);
            return id;
        }

        public bool IsEquipped(EquipmentCategory category, string equipmentId)
        {
            return !string.IsNullOrEmpty(equipmentId) &&
                   _equippedByCategory.TryGetValue(category, out string current) &&
                   string.Equals(current, equipmentId, StringComparison.Ordinal);
        }

        public bool Equip(EquipmentCategory category, string equipmentId)
        {
            if (!IsOwned(equipmentId))
                return false;

            _equippedByCategory[category] = equipmentId;
            return true;
        }

        public void LoadState(List<string> ownedIds, List<EquippedSlotRecord> equippedRecords)
        {
            _ownedIds.Clear();
            if (ownedIds != null)
            {
                for (int i = 0; i < ownedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ownedIds[i]))
                        _ownedIds.Add(ownedIds[i]);
                }
            }

            _equippedByCategory.Clear();
            if (equippedRecords != null)
            {
                for (int i = 0; i < equippedRecords.Count; i++)
                {
                    EquippedSlotRecord rec = equippedRecords[i];
                    if (rec != null && _ownedIds.Contains(rec.equipmentId))
                    {
                        _equippedByCategory[rec.category] = rec.equipmentId;
                    }
                }
            }
        }

        public void ExportState(List<string> ownedOut, List<EquippedSlotRecord> equippedOut)
        {
            ownedOut.Clear();
            ownedOut.AddRange(_ownedIds);

            equippedOut.Clear();
            foreach (KeyValuePair<EquipmentCategory, string> kvp in _equippedByCategory)
            {
                equippedOut.Add(new EquippedSlotRecord
                {
                    category = kvp.Key,
                    equipmentId = kvp.Value
                });
            }
        }
    }
}
