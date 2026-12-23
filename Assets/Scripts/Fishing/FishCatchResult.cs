namespace IslandFishing.Fishing
{
    /// <summary>
    /// Represents a caught fish instance with its rolled weight and species metadata.
    /// </summary>
    public readonly struct FishCatchResult
    {
        public FishData Fish { get; }
        public float WeightKg { get; }

        public FishCatchResult(FishData fish, float weightKg)
        {
            Fish = fish;
            WeightKg = weightKg;
        }
    }
}
