using System;

namespace SnowGame
{
    public enum RoundPhase { Loading, Menu, Card, Countdown, Playing, Paused, Result }

    public sealed class RoundFlow
    {
        public RoundPhase Phase { get; private set; } = RoundPhase.Loading;
        public bool RunsGameplay => Phase == RoundPhase.Playing;
        public bool PausesGameAudio => Phase == RoundPhase.Paused || Phase == RoundPhase.Result;

        public event Action Changed;

        public void ShowMenu() => SetPhase(RoundPhase.Menu);
        public void BeginLoading() => SetPhase(RoundPhase.Loading);

        public void RoomLoaded(bool hasRound, bool menuOpen)
        {
            if (menuOpen) ShowMenu();
            else SetPhase(hasRound ? RoundPhase.Card : RoundPhase.Playing);
        }

        public void StartCountdown() => Transition(RoundPhase.Card, RoundPhase.Countdown);
        public void FinishCountdown() => Transition(RoundPhase.Countdown, RoundPhase.Playing);
        public void Pause() => Transition(RoundPhase.Playing, RoundPhase.Paused);
        public void Resume() => Transition(RoundPhase.Paused, RoundPhase.Playing);
        public void FinishRound() => Transition(RoundPhase.Playing, RoundPhase.Result);

        private void Transition(RoundPhase from, RoundPhase to)
        {
            if (Phase == from) SetPhase(to);
        }

        private void SetPhase(RoundPhase value)
        {
            if (Phase == value) return;
            Phase = value;
            Changed?.Invoke();
        }
    }
}
