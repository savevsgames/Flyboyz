namespace Flyboyz.Core
{
    /// <summary>Marks the engine-free assembly so smoke tests can find it.</summary>
    public static class CoreInfo
    {
        /// <summary>Simulation step in seconds, from the P1 flight contract.</summary>
        public const float FixedStepSeconds = 0.02f;
    }
}
