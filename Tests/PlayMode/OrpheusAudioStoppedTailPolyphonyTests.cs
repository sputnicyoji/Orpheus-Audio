using NUnit.Framework;
using Orpheus.Audio.Core;
using UnityEngine;

namespace Orpheus.Audio.Tests
{
    public sealed partial class OrpheusAudioSessionTests
    {
        private const ushort StoppedTail2DKey = 910;
        private const ushort StoppedTail3DKey = 911;
        private const ushort StoppedTailVoiceKey = 912;
        private const ushort StoppedTailWorldKey = 913;

        [TestCase(false, TestName = "Play_StoppedTail_SameFrameReplayAtCapOneIsAdmitted")]
        [TestCase(true, TestName = "PlayAt_StoppedTail_SameFrameReplayAtCapOneIsAdmitted")]
        public void StoppedTail_SameFrameReplayAtCapOneIsAdmitted(bool spatial)
        {
            using (var fixture = new SessionFixture())
            {
                var keyValue = spatial ? StoppedTail3DKey : StoppedTail2DKey;
                fixture.SetEvents(spatial
                    ? fixture.CreateSpatialPlaybackEvent(keyValue, category: OrpheusCategory.SfxCombat)
                    : fixture.CreatePlaybackEvent(keyValue, category: OrpheusCategory.SfxCombat));
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble;
                var key = new OrpheusAudioKey(keyValue);
                manager.Tick(realtime, 0f);
                PlayStoppedTailKey(manager, key, spatial);
                manager.Tick(realtime + 0.1d, 0.1f);

                manager.StopAll(OrpheusBus.SfxCombat);
                PlayStoppedTailKey(manager, key, spatial);

                Assert.That(manager.TryGetDiagnostics(out var replayed), Is.True);
                Assert.That(replayed.Counters.PolyphonyRejected, Is.Zero);
                Assert.That(replayed.Counters.PoolCapacityRejected, Is.Zero);
                Assert.That(replayed.FadingCount, Is.EqualTo(1));
                Assert.That(ActiveTransientCount(replayed, spatial), Is.EqualTo(2));

                manager.Tick(realtime + 0.115d, StopAllDeclickSeconds);

                Assert.That(manager.TryGetDiagnostics(out var declicked), Is.True);
                Assert.That(declicked.FadingCount, Is.Zero);
                Assert.That(ActiveTransientCount(declicked, spatial), Is.EqualTo(1));
                DisposeBound(fixture, manager);
            }
        }

        [Test]
        public void Play_StoppedTail_KeepsNonUiOccupancyUntilDeclickEnds()
        {
            using (var fixture = new SessionFixture())
            {
                // Priority 0 cannot be stolen by the voice's 128, so only the tail's slot could free room.
                fixture.SetEvents(
                    fixture.CreatePlaybackEvent(StoppedTailVoiceKey, category: OrpheusCategory.SfxCombat),
                    fixture.CreatePlaybackEvent(
                        StoppedTailWorldKey,
                        priority: 0,
                        category: OrpheusCategory.SfxWorld));
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble;
                var voice = new OrpheusAudioKey(StoppedTailVoiceKey);
                manager.Tick(realtime, 0f);
                manager.Play(voice);
                manager.Play(new OrpheusAudioKey(StoppedTailWorldKey));
                manager.Tick(realtime + 0.1d, 0.1f);

                manager.StopAll(OrpheusBus.SfxCombat);
                manager.Play(voice);

                Assert.That(manager.TryGetDiagnostics(out var duringDeclick), Is.True);
                Assert.That(duringDeclick.Counters.PolyphonyRejected, Is.Zero);
                Assert.That(duringDeclick.Counters.PoolCapacityRejected, Is.EqualTo(1));
                Assert.That(duringDeclick.Transient2DActiveCount, Is.EqualTo(2));

                manager.Tick(realtime + 0.115d, StopAllDeclickSeconds);
                manager.Play(voice);

                Assert.That(manager.TryGetDiagnostics(out var afterDeclick), Is.True);
                Assert.That(afterDeclick.Counters.PoolCapacityRejected, Is.EqualTo(1));
                Assert.That(afterDeclick.Transient2DActiveCount, Is.EqualTo(2));
                DisposeBound(fixture, manager);
            }
        }

        private static void PlayStoppedTailKey(
            OrpheusAudioManager manager,
            OrpheusAudioKey key,
            bool spatial)
        {
            if (spatial)
            {
                manager.PlayAt(key, new Vector3(1f, 0f, 0f));
            }
            else
            {
                manager.Play(key);
            }
        }

        private static int ActiveTransientCount(OrpheusAudioDiagnostics diagnostics, bool spatial)
        {
            return spatial ? diagnostics.Transient3DActiveCount : diagnostics.Transient2DActiveCount;
        }
    }
}
