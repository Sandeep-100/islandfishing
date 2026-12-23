using IslandFishing.Fishing;
using UnityEngine;

namespace IslandFishing.Cooking
{
    /// <summary>
    /// Configurable cooking definition linked to an existing FishData species.
    /// </summary>
    [CreateAssetMenu(fileName = "Cookable_NewFish", menuName = "IslandFishing/Cookable Fish Data")]
    public class CookableFishData : ScriptableObject
    {
        [SerializeField] private FishData sourceFish;
        [SerializeField] private string cookedDisplayName = "Grilled Fish";
        [Min(0.5f)]
        [SerializeField] private float cookDurationSeconds = 2.5f;
        [Min(0f)]
        [SerializeField] private float staminaRestoreAmount = 20f;

        public FishData SourceFish => sourceFish;
        public string CookedDisplayName => cookedDisplayName;
        public float CookDurationSeconds => cookDurationSeconds;
        public float StaminaRestoreAmount => staminaRestoreAmount;
    }
}
