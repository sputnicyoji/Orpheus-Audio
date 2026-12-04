using NUnit.Framework;
using Orpheus.Audio.Core;
using UnityEngine;

namespace Orpheus.Audio.Tests
{
    public sealed partial class OrpheusAudioSessionTests
    {
        private const ushort BirthGrace2DKey = 900;
        private const ushort BirthGrace3DKey = 901;
        private const ushort BirthGracePinKey = 902;

        [TestCase(false, 0.016665f, 4, 7, 0,
            TestName = "Play_ReplacementBirthGrace_RetriggersEveryFourTicksAtCapOne")]
        [TestCase(true, 0.016665f, 4, 7, 0,
            TestName = "PlayAt_ReplacementBirthGrace_RetriggersEveryFourTicksAtCapOne")]
        [TestCase(false, 1f / 30f, 2, 7, 0,
            TestName = "Play_ReplacementBirthGrace_RetriggersEveryTwoTicksAtThirtyFps")]
        [TestCase(true, 1f / 30f, 2, 7, 0,
            TestName = "PlayAt_ReplacementBirthGrace_RetriggersEveryTwoTicksAtThirtyFps")]
        // Three Ticks of 0.016665 are 49.995ms, just under the grace.
        [TestCase(false, 0.016665f, 3, 3, 4,
            TestName = "Play_ReplacementBirthGrace_KeepsFiftyMillisecondBoundary")]
        public void ReplacementBirthGrace_CapOneRetrigger(
            bool spatial,
            float tickDelta,
            int ticksBetween,
            int expectedStolen,
            int expectedPolyphonyRejected)
        {
            var diagnostics = RunCapOneRetrigger(spatial, tickDelta, ticksBetween);

            Assert.That(diagnostics.Counters.Stolen, Is.EqualTo(expectedStolen));
            Assert.That(
                diagnostics.Counters.PolyphonyRejected,
                Is.EqualTo(expectedPolyphonyRejected));
        }

        [Test]
        public void Play_ReplacementBirthGrace_RejectsRequestDuringDeclick()
        {
            using (var fixture = new SessionFixture())
            {
                fixture.SetEvents(fixture.CreatePlaybackEvent(BirthGracePinKey));
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble;
                var key = new OrpheusAudioKey(BirthGracePinKey);
                manager.Tick(realtime, 0f);

                manager.Play(key);
                manager.Tick(realtime + 0.05d, 0.05f);
                manager.Play(key);
                manager.Play(key);

                Assert.That(manager.TryGetDiagnostics(out var diagnostics), Is.True);
                Assert.That(diagnostics.Counters.PolyphonyRejected, Is.EqualTo(1));
                Assert.That(diagnostics.Counters.Stolen, Is.EqualTo(1));
                Assert.That(diagnostics.PendingCount, Is.EqualTo(1));
                DisposeBound(fixture, manager);
            }
        }

        [Test]
        public void Play_ReplacementBirthGrace_CompletesFullDurationFromStart()
        {
            using (var fixture = new SessionFixture())
            {
                fixture.SetEvents(fixture.CreatePlaybackEvent(BirthGracePinKey));
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble;
                var key = new OrpheusAudioKey(BirthGracePinKey);
                manager.Tick(realtime, 0f);

                manager.Play(key);
                manager.Tick(realtime + 0.05d, 0.05f);
                manager.Play(key);
                // The declick completes and the replacement starts with birth age 0.02.
                manager.Tick(realtime + 0.07d, 0.02f);
                manager.Tick(realtime + 1.06d, 0.99f);

                Assert.That(manager.TryGetDiagnostics(out var beforeEnd), Is.True);
                Assert.That(beforeEnd.Transient2DActiveCount, Is.EqualTo(1));

                manager.Tick(realtime + 1.08d, 0.02f);

                Assert.That(manager.TryGetDiagnostics(out var afterEnd), Is.True);
                Assert.That(afterEnd.Transient2DActiveCount, Is.Zero);
                DisposeBound(fixture, manager);
            }
        }

        private static OrpheusAudioDiagnostics RunCapOneRetrigger(
            bool spatial,
            float tickDelta,
            int ticksBetween)
        {
            using (var fixture = new SessionFixture())
            {
                var keyValue = spatial ? BirthGrace3DKey : BirthGrace2DKey;
                fixture.SetEvents(spatial
                    ? fixture.CreateSpatialPlaybackEvent(
                        keyValue,
                        polyphonyCap: 1,
                        cooldownSeconds: 0.02f)
                    : fixture.CreatePlaybackEvent(
                        keyValue,
                        polyphonyCap: 1,
                        cooldownSeconds: 0.02f));
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble;
                var key = new OrpheusAudioKey(keyValue);
                manager.Tick(realtime, 0f);

                for (var request = 0; request < 8; request++)
                {
                    if (spatial)
                    {
                        manager.PlayAt(key, new Vector3(1f, 0f, 0f));
                    }
                    else
                    {
                        manager.Play(key);
                    }

                    for (var tick = 0; tick < ticksBetween; tick++)
                    {
                        realtime += tickDelta;
                        manager.Tick(realtime, tickDelta);
                    }
                }

                Assert.That(manager.TryGetDiagnostics(out var diagnostics), Is.True);
                DisposeBound(fixture, manager);
                return diagnostics;
            }
        }
    }
}
