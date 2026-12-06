using System;

namespace SnowGame
{
    public readonly struct RoundPacing
    {
        public int DurationSeconds { get; }
        public int WarningSeconds { get; }
        public float MouseSpeedMultiplier { get; }
        public bool FasterThanFirstRound { get; }

        public RoundPacing(int roundIndex, int durationSeconds, int warningSeconds,
            float initialMouseMultiplier, float mouseGainPerRound)
        {
            DurationSeconds = Math.Max(1, durationSeconds);
            WarningSeconds = Math.Min(DurationSeconds, Math.Max(0, warningSeconds));

            float initial = Math.Max(0.05f, initialMouseMultiplier);
            MouseSpeedMultiplier = initial + Math.Max(0, roundIndex) * Math.Max(0f, mouseGainPerRound);
            FasterThanFirstRound = MouseSpeedMultiplier > initial;
        }

        public bool IsWarningActive(float secondsLeft) =>
            WarningSeconds > 0 && secondsLeft > 0f && secondsLeft <= WarningSeconds;
    }
}
