using UnityEngine;

namespace IslandFishing.Equipment
{
    /// <summary>
    /// Configurable ScriptableObject definition for rods, reels, lines, and baits.
    /// Every stat directly affects existing fishing mechanics via EquipmentManager.
    /// </summary>
    [CreateAssetMenu(fileName = "Equip_NewItem", menuName = "IslandFishing/Equipment Data")]
    public class FishingEquipmentData : ScriptableObject
    {
        [Header("Identity & Shop")]
        [SerializeField] private string equipmentId = "rod_basic";
        [SerializeField] private string displayName = "Basic Rod";
        [SerializeField] private EquipmentCategory category = EquipmentCategory.Rod;
        [Min(0)]
        [SerializeField] private int price;
        [SerializeField] private bool unlockedByDefault;
        [TextArea(2, 3)]
        [SerializeField] private string description = "Starter fishing gear.";

        [Header("Rod Stats")]
        [SerializeField] private float castDistanceBonus;
        [Range(0f, 0.4f)]
        [SerializeField] private float castControlBonus;

        [Header("Reel Stats")]
        [SerializeField] private float reelSpeedMultiplier = 1.0f;
        [Range(0f, 0.5f)]
        [SerializeField] private float resistanceControl;

        [Header("Line Stats")]
        [SerializeField] private float maxStrengthKg = 2.5f;
        [SerializeField] private float durabilityMultiplier = 1.0f;

        [Header("Bait Stats")]
        [SerializeField] private float biteSpeedMultiplier = 1.0f;
        [SerializeField] private float uncommonWeightMultiplier = 1.0f;
        [SerializeField] private float rareWeightMultiplier = 1.0f;
        [SerializeField] private float freshwaterAttractionMultiplier = 1.0f;

        public string EquipmentId => equipmentId;
        public string DisplayName => displayName;
        public EquipmentCategory Category => category;
        public int Price => price;
        public bool UnlockedByDefault => unlockedByDefault;
        public string Description => description;

        public float CastDistanceBonus => castDistanceBonus;
        public float CastControlBonus => castControlBonus;
        public float ReelSpeedMultiplier => reelSpeedMultiplier;
        public float ResistanceControl => resistanceControl;
        public float MaxStrengthKg => maxStrengthKg;
        public float DurabilityMultiplier => durabilityMultiplier;
        public float BiteSpeedMultiplier => biteSpeedMultiplier;
        public float UncommonWeightMultiplier => uncommonWeightMultiplier;
        public float RareWeightMultiplier => rareWeightMultiplier;
        public float FreshwaterAttractionMultiplier => freshwaterAttractionMultiplier;

        public string GetStatsSummary()
        {
            switch (category)
            {
                case EquipmentCategory.Rod:
                    return $"Cast Distance: +{castDistanceBonus:0.0} m\nCast Control: +{castControlBonus * 100f:0}%";
                case EquipmentCategory.Reel:
                    return $"Reel Speed: {reelSpeedMultiplier:0.00}x\nResistance Control: +{resistanceControl * 100f:0}%";
                case EquipmentCategory.Line:
                    return $"Max Strength: {maxStrengthKg:0.0} kg\nDurability: {durabilityMultiplier:0.00}x";
                case EquipmentCategory.Bait:
                    return $"Bite Speed: {biteSpeedMultiplier:0.00}x\nUncommon Odds: {uncommonWeightMultiplier:0.00}x\nRare Odds: {rareWeightMultiplier:0.00}x\nFreshwater Bonus: {freshwaterAttractionMultiplier:0.00}x";
                default:
                    return string.Empty;
            }
        }
    }
}
