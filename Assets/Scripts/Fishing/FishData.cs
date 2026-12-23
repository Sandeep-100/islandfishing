using UnityEngine;

namespace IslandFishing.Fishing
{
    /// <summary>
    /// Configurable ScriptableObject definition for a fish species.
    /// </summary>
    [CreateAssetMenu(fileName = "Fish_NewSpecies", menuName = "IslandFishing/Fish Data")]
    public class FishData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string fishName = "Bluegill";
        [SerializeField] private FishRarity rarity = FishRarity.Common;
        [SerializeField] private Color previewTint = new Color(0.28f, 0.56f, 0.82f, 1f);

        [Header("Physical & Economy")]
        [SerializeField] private float minWeightKg = 0.25f;
        [SerializeField] private float maxWeightKg = 0.90f;
        [SerializeField] private int baseSellingValue = 12;

        [Header("Fishing Mechanics")]
        [Range(0.05f, 1f)]
        [SerializeField] private float catchDifficulty = 0.2f;
        [Range(0.05f, 1f)]
        [SerializeField] private float resistance = 0.18f;
        [Min(0.1f)]
        [SerializeField] private float spawnWeight = 60f;

        public string FishName => fishName;
        public FishRarity Rarity => rarity;
        public Color PreviewTint => previewTint;
        public float MinWeightKg => minWeightKg;
        public float MaxWeightKg => maxWeightKg;
        public int BaseSellingValue => baseSellingValue;
        public float CatchDifficulty => catchDifficulty;
        public float Resistance => resistance;
        public float SpawnWeight => spawnWeight;
    }
}
