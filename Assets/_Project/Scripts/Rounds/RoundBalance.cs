using UnityEngine;

namespace SnowGame
{
    public sealed class RoundBalance : ScriptableObject
    {
        [Header("Round timer")]
        [SerializeField, Min(1)] private int durationSeconds = 60;
        [SerializeField, Min(0)] private int extraSecondsPerRound = 15;
        [Tooltip("Seconds before the end when the timer changes colour. Zero disables the warning.")]
        [SerializeField, Min(0)] private int warningSeconds = 10;

        [Header("Mouse movement")]
        [Tooltip("Multiplies the mouse's base walking speed in round one.")]
        [SerializeField, Min(0.05f)] private float initialMouseMultiplier = 1f;
        [Tooltip("Added to the multiplier each round. Applied to each later level.")]
        [SerializeField, Min(0f)] private float mouseGainPerRound = 0.1f;

        internal RoundPacing ForRound(int roundIndex) =>
            new RoundPacing(roundIndex, durationSeconds + roundIndex * extraSecondsPerRound, warningSeconds, initialMouseMultiplier, mouseGainPerRound);

        internal static RoundBalance Load()
        {
            var balance = Resources.Load<RoundBalance>("RoundBalance");
            if (balance) return balance;

            Debug.LogWarning("Missing Resources/RoundBalance.asset. Using the default round settings.");
            return CreateInstance<RoundBalance>();
        }
    }
}
