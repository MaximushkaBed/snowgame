using System.Collections.Generic;
using NUnit.Framework;

namespace SnowGame.Tests
{
    public class RoundFlowTests
    {
        private RoundFlow flow;

        [SetUp]
        public void SetUp() => flow = new RoundFlow();

        [Test]
        public void TitleKeepsRoomStillRegardlessOfStartupOrder()
        {
            flow.ShowMenu();
            flow.RoomLoaded(hasRound: true, menuOpen: true);
            AssertState(RoundPhase.Menu, runs: false, quiet: false);

            flow.RoomLoaded(hasRound: true, menuOpen: false);
            flow.ShowMenu();
            AssertState(RoundPhase.Menu, runs: false, quiet: false);
        }

        [Test]
        public void EscapeAndResumeOnlyAffectAnActiveRound()
        {
            flow.RoomLoaded(hasRound: true, menuOpen: false);
            flow.Pause();
            flow.Resume();
            AssertState(RoundPhase.Card, runs: false, quiet: false);
            flow.StartCountdown();
            flow.Pause();
            flow.Resume();
            AssertState(RoundPhase.Countdown, runs: false, quiet: false);
            flow.FinishCountdown();
            flow.Pause();
            AssertState(RoundPhase.Paused, runs: false, quiet: true);
            flow.Resume();
            AssertState(RoundPhase.Playing, runs: true, quiet: false);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OpeningMapKeepsGameplayFrozenUntilNextCountdown(bool fromPause)
        {
            StartRound();
            if (fromPause) flow.Pause();
            else flow.FinishRound();
            AssertState(fromPause ? RoundPhase.Paused : RoundPhase.Result, runs: false, quiet: true);

            var changes = new List<RoundPhase>();
            flow.Changed += () => changes.Add(flow.Phase);
            flow.ShowMenu();
            flow.Pause();
            flow.Resume();
            AssertState(RoundPhase.Menu, runs: false, quiet: false);
            flow.BeginLoading();
            flow.Resume();
            flow.RoomLoaded(hasRound: true, menuOpen: false);
            flow.StartCountdown();
            flow.FinishCountdown();
            Assert.That(changes, Is.EqualTo(new[] {
                RoundPhase.Menu, RoundPhase.Loading, RoundPhase.Card, RoundPhase.Countdown, RoundPhase.Playing
            }));
        }

        [Test]
        public void RestartFromPauseSkipsTheOldPlayingState()
        {
            StartRound();
            flow.Pause();
            flow.BeginLoading();
            AssertState(RoundPhase.Loading, runs: false, quiet: false);
            flow.RoomLoaded(hasRound: true, menuOpen: false);
            flow.Resume();
            AssertState(RoundPhase.Card, runs: false, quiet: false);
        }

        [Test]
        public void ResultIgnoresLateCountdownAndPauseInput()
        {
            StartRound();
            flow.FinishRound();
            flow.FinishCountdown();
            flow.Pause();
            flow.Resume();
            AssertState(RoundPhase.Result, runs: false, quiet: true);
        }

        [Test]
        public void SceneWithoutRoundSupportsFreePlayAndPause()
        {
            flow.RoomLoaded(hasRound: false, menuOpen: false);
            AssertState(RoundPhase.Playing, runs: true, quiet: false);
            flow.Pause();
            flow.Resume();
            AssertState(RoundPhase.Playing, runs: true, quiet: false);
        }

        private void StartRound()
        {
            flow.RoomLoaded(hasRound: true, menuOpen: false);
            flow.StartCountdown();
            flow.FinishCountdown();
        }

        private void AssertState(RoundPhase phase, bool runs, bool quiet)
        {
            Assert.That(flow.Phase, Is.EqualTo(phase));
            Assert.That(flow.RunsGameplay, Is.EqualTo(runs));
            Assert.That(flow.PausesGameAudio, Is.EqualTo(quiet));
        }
    }
}
