using System;
using NUnit.Framework;
using Orpheus.Audio.Core;
using UnityEngine;

namespace Orpheus.Audio.Tests
{
    public sealed partial class OrpheusAudioSessionTests
    {
        [Test]
        public void Create_Transient2DCapacity_AcceptsTwelveLeafBank()
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                Assert.That(fixture.Sources.Length, Is.EqualTo(32));
                Assert.That(fixture.Create(out var manager).Success, Is.True);
                Assert.That(manager.TryGetDiagnostics(out var diagnostics), Is.True);
                Assert.That(diagnostics.IsVoiceBudgetDegraded, Is.False);
                manager.Dispose();
            }
        }

        [TestCase(3, "None")]
        [TestCase(13, "None")]
        [TestCase(12, "NullRole")]
        [TestCase(12, "NameGap")]
        public void Create_Transient2DCapacity_RejectsInvalidShape(int transient2DCount, string defect)
        {
            using (var fixture = new SessionFixture(transient2DCount: transient2DCount))
            {
                if (defect == "NullRole")
                {
                    fixture.SetTransient2DRole(null);
                }
                else if (defect == "NameGap")
                {
                    fixture.Sources[12 + 11].name = "OneShot2D_12";
                }

                var result = fixture.Create(out _);

                Assert.That(result.Success, Is.False);
                Assert.That(result.ErrorCode, Is.EqualTo(OrpheusAudioInitErrorCode.InvalidSourceBank));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Tick_Transient2DCapacity_FailsClosedWhenRoleLengthChanges(bool nullRole)
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble + 0.1d;
                manager.Tick(realtime, 0f);
                if (nullRole)
                {
                    fixture.SetTransient2DRole(null);
                }
                else
                {
                    var shorter = new AudioSource[8];
                    Array.Copy(fixture.Sources, 12, shorter, 0, shorter.Length);
                    fixture.SetTransient2DRole(shorter);
                }

                manager.Tick(realtime + 0.1d, 0.1f);

                Assert.That(manager.TryGetDiagnostics(out var diagnostics), Is.True);
                Assert.That(diagnostics.Lifecycle, Is.EqualTo(OrpheusAudioLifecycle.Disabled));
                Assert.That(
                    diagnostics.DisableReason,
                    Is.EqualTo(OrpheusAudioDisableReason.OwnedSourceReferenceChanged));
                DisposeBound(fixture, manager);
            }
        }

        [TestCase(4, 23, true)]
        [TestCase(4, 24, false)]
        [TestCase(12, 31, true)]
        [TestCase(12, 32, false)]
        public void Create_Transient2DCapacity_DegradesBelowTwentyPlusN(
            int transient2DCount,
            int realVoices,
            bool degraded)
        {
            using (var fixture = new SessionFixture(transient2DCount: transient2DCount))
            {
                fixture.AudioSystem.Configuration =
                    new OrpheusAudioSystemConfiguration(1024, 48000, realVoices, 64);

                Assert.That(fixture.Create(out var manager).Success, Is.True);
                Assert.That(manager.TryGetDiagnostics(out var diagnostics), Is.True);
                Assert.That(diagnostics.IsVoiceBudgetDegraded, Is.EqualTo(degraded));
                manager.Dispose();
            }
        }

        [Test]
        public void Play_Transient2DCapacity_ReservesTwoSlotsForUiAtTwelve()
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                var events = new OrpheusAudioEvent[13];
                for (var index = 0; index < 11; index++)
                {
                    events[index] = fixture.CreatePlaybackEvent(
                        (ushort)(300 + index),
                        category: index % 2 == 0 ? OrpheusCategory.SfxCombat : OrpheusCategory.SfxWorld);
                }

                events[11] = fixture.CreatePlaybackEvent(311, category: OrpheusCategory.SfxUi);
                events[12] = fixture.CreatePlaybackEvent(312, category: OrpheusCategory.SfxUi);
                fixture.SetEvents(events);
                var manager = fixture.CreateReadyManager(out _);

                for (var index = 0; index < 11; index++)
                {
                    manager.Play(new OrpheusAudioKey((ushort)(300 + index)));
                }

                Assert.That(manager.TryGetDiagnostics(out var nonUi), Is.True);
                Assert.That(nonUi.Transient2DActiveCount, Is.EqualTo(10));
                Assert.That(nonUi.Counters.PoolCapacityRejected, Is.EqualTo(1));
                Assert.That(fixture.Sources[22].clip, Is.Null);
                Assert.That(fixture.Sources[23].clip, Is.Null);

                manager.Play(new OrpheusAudioKey(311));
                manager.Play(new OrpheusAudioKey(312));

                Assert.That(manager.TryGetDiagnostics(out var full), Is.True);
                Assert.That(full.Transient2DActiveCount, Is.EqualTo(12));
                Assert.That(full.Counters.PoolCapacityRejected, Is.EqualTo(1));
                Assert.That(fixture.Sources[22].clip, Is.SameAs(events[11].GetClip(0)));
                Assert.That(fixture.Sources[23].clip, Is.SameAs(events[12].GetClip(0)));
                DisposeBound(fixture, manager);
            }
        }

        [Test]
        public void Play_Transient2DCapacity_StealsOrdinaryVictimInUpperSlot()
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                var events = new OrpheusAudioEvent[11];
                for (var index = 0; index < 10; index++)
                {
                    events[index] = fixture.CreatePlaybackEvent(
                        (ushort)(320 + index),
                        priority: (byte)(index == 9 ? 200 : 100),
                        category: OrpheusCategory.SfxWorld);
                }

                events[10] = fixture.CreatePlaybackEvent(
                    330,
                    priority: 100,
                    category: OrpheusCategory.SfxCombat);
                fixture.SetEvents(events);
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble;
                manager.Tick(realtime, 0f);
                for (var index = 0; index < 10; index++)
                {
                    manager.Play(new OrpheusAudioKey((ushort)(320 + index)));
                }

                manager.Tick(realtime + 0.05d, 0.05f);
                manager.Play(new OrpheusAudioKey(330));

                Assert.That(manager.TryGetDiagnostics(out var accepted), Is.True);
                Assert.That(accepted.Counters.Stolen, Is.EqualTo(1));
                Assert.That(accepted.PendingCount, Is.EqualTo(1));
                Assert.That(accepted.FadingCount, Is.EqualTo(1));
                Assert.That(accepted.Transient2DActiveCount, Is.EqualTo(10));
                Assert.That(fixture.Sources[21].clip, Is.SameAs(events[9].GetClip(0)));

                manager.Tick(realtime + 0.065d, 0.015f);

                Assert.That(manager.TryGetDiagnostics(out var started), Is.True);
                Assert.That(started.PendingCount, Is.Zero);
                Assert.That(started.FadingCount, Is.Zero);
                Assert.That(fixture.Sources[21].clip, Is.SameAs(events[10].GetClip(0)));
                Assert.That(fixture.Sources[22].clip, Is.Null);
                DisposeBound(fixture, manager);
            }
        }

        [Test]
        public void Play_Transient2DCapacity_StealsSameKeyVictimInUpperSlot()
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                var events = new OrpheusAudioEvent[9];
                for (var index = 0; index < 9; index++)
                {
                    events[index] = fixture.CreatePlaybackEvent(
                        (ushort)(340 + index),
                        category: OrpheusCategory.SfxWorld,
                        polyphonyCap: 1);
                }

                fixture.SetEvents(events);
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble;
                manager.Tick(realtime, 0f);
                for (var index = 0; index < 9; index++)
                {
                    manager.Play(new OrpheusAudioKey((ushort)(340 + index)));
                }

                Assert.That(fixture.Sources[20].clip, Is.SameAs(events[8].GetClip(0)));

                manager.Tick(realtime + 0.05d, 0.05f);
                manager.Play(new OrpheusAudioKey(348));

                Assert.That(manager.TryGetDiagnostics(out var accepted), Is.True);
                Assert.That(accepted.Counters.Stolen, Is.EqualTo(1));
                Assert.That(accepted.PendingCount, Is.EqualTo(1));
                Assert.That(accepted.Transient2DActiveCount, Is.EqualTo(9));
                Assert.That(accepted.Counters.PoolCapacityRejected, Is.Zero);

                manager.Tick(realtime + 0.065d, 0.015f);

                Assert.That(manager.TryGetDiagnostics(out var started), Is.True);
                Assert.That(started.PendingCount, Is.Zero);
                Assert.That(started.Transient2DActiveCount, Is.EqualTo(9));
                Assert.That(fixture.Sources[20].clip, Is.SameAs(events[8].GetClip(0)));
                Assert.That(fixture.Sources[21].clip, Is.Null);
                DisposeBound(fixture, manager);
            }
        }

        [Test]
        public void PersistentRoles_Transient2DCapacity_UseShiftedSources()
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                fixture.SetProfileDurations(0.8f, 0.4f, 0.2f);
                var bgmA = fixture.CreateBgmEvent(350);
                var bgmB = fixture.CreateBgmEvent(351);
                var ambienceX = fixture.CreateProfileAmbienceEvent(352);
                var ambienceY = fixture.CreateProfileAmbienceEvent(353);
                var loop = fixture.CreateGlobalLoopEvent(354);
                fixture.SetEvents(bgmA, bgmB, ambienceX, ambienceY, loop);
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble + 0.1d;

                manager.ApplyProfile(PersistentIntent(1, OrpheusBaseState.Peace, 350, 352));
                manager.Tick(realtime, 0f);
                manager.Tick(realtime + 0.8d, 0.8f);
                manager.PlayLoop(new OrpheusAudioKey(354));
                manager.Tick(realtime + 0.81d, 0.01f);

                Assert.That(fixture.BgmZero, Is.SameAs(fixture.Sources[24]));
                Assert.That(fixture.ProfileAmbienceZero, Is.SameAs(fixture.Sources[26]));
                Assert.That(fixture.Sources[24].clip, Is.SameAs(bgmA.GetClip(0)));
                Assert.That(fixture.Sources[26].clip, Is.SameAs(ambienceX.GetClip(0)));
                var loopSource = fixture.FindGlobalLoopSource(loop.GetClip(0));
                Assert.That(Array.IndexOf(fixture.Sources, loopSource), Is.EqualTo(28));
                for (var sourceIndex = 12; sourceIndex < 24; sourceIndex++)
                {
                    AssertNormalized(fixture.Sources[sourceIndex]);
                }

                manager.ApplyProfile(PersistentIntent(2, OrpheusBaseState.Peace, 351, 353));
                manager.Tick(realtime + 0.82d, 0.01f);
                manager.Tick(realtime + 1.12d, 0.3f);
                fixture.BgmZero.timeSamples = 1000;
                fixture.ProfileAmbienceOne.timeSamples = 2000;
                loopSource.timeSamples = 3000;

                fixture.Host.HandleApplicationFocusChanged(false);

                Assert.That(manager.TryGetDiagnostics(out var suspended), Is.True);
                Assert.That(suspended.BgmActiveCount, Is.EqualTo(1));
                Assert.That(suspended.ProfileAmbienceActiveCount, Is.EqualTo(1));
                Assert.That(suspended.GlobalLoopActiveCount, Is.EqualTo(1));
                Assert.That(fixture.Sources[24].clip, Is.SameAs(bgmA.GetClip(0)));
                AssertNormalized(fixture.Sources[25]);
                AssertNormalized(fixture.Sources[26]);
                Assert.That(fixture.Sources[27].clip, Is.SameAs(ambienceY.GetClip(0)));
                Assert.That(fixture.Sources[24].timeSamples, Is.EqualTo(1000));
                Assert.That(fixture.Sources[27].timeSamples, Is.EqualTo(2000));
                Assert.That(loopSource.timeSamples, Is.EqualTo(3000));
                Assert.That(fixture.Sources[24].isPlaying, Is.False);
                Assert.That(fixture.Sources[27].isPlaying, Is.False);
                Assert.That(loopSource.isPlaying, Is.False);
                for (var sourceIndex = 12; sourceIndex < 24; sourceIndex++)
                {
                    AssertNormalized(fixture.Sources[sourceIndex]);
                }

                fixture.Host.HandleApplicationFocusChanged(true);

                Assert.That(manager.TryGetDiagnostics(out var resumed), Is.True);
                Assert.That(resumed.TransportState, Is.EqualTo(OrpheusTransportState.Active));
                Assert.That(resumed.BgmActiveCount, Is.EqualTo(1));
                Assert.That(resumed.ProfileAmbienceActiveCount, Is.EqualTo(1));
                Assert.That(resumed.GlobalLoopActiveCount, Is.EqualTo(1));
                Assert.That(fixture.Sources[24].timeSamples, Is.EqualTo(1000));
                Assert.That(fixture.Sources[27].timeSamples, Is.EqualTo(2000));
                Assert.That(loopSource.timeSamples, Is.EqualTo(3000));
                Assert.That(fixture.Sources[24].isPlaying, Is.True);
                Assert.That(fixture.Sources[27].isPlaying, Is.True);
                Assert.That(loopSource.isPlaying, Is.True);
                DisposeBound(fixture, manager);
            }
        }

        [Test]
        public void StopAll_Transient2DCapacity_NormalizesAllThirtyTwoSources()
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                var events = SaturateEvents(fixture, 360);
                var manager = fixture.CreateReadyManager(out _);
                var realtime = StopAllRealtime();
                StartSaturatedSession(manager, events, realtime);
                Assert.That(manager.TryGetDiagnostics(out var saturated), Is.True);
                Assert.That(saturated.Transient2DActiveCount, Is.EqualTo(12));
                Assert.That(saturated.BgmActiveCount, Is.EqualTo(1));
                Assert.That(saturated.ProfileAmbienceActiveCount, Is.EqualTo(1));
                Assert.That(saturated.GlobalLoopActiveCount, Is.EqualTo(1));

                manager.StopAll(OrpheusBus.Master);
                manager.Tick(realtime + 0.515d, StopAllDeclickSeconds);
                manager.Tick(realtime + 2d, 1.485f);

                Assert.That(manager.TryGetDiagnostics(out var stopped), Is.True);
                Assert.That(stopped.Transient2DActiveCount, Is.Zero);
                Assert.That(stopped.BgmActiveCount, Is.Zero);
                Assert.That(stopped.ProfileAmbienceActiveCount, Is.Zero);
                Assert.That(stopped.GlobalLoopActiveCount, Is.Zero);
                Assert.That(fixture.Sources.Length, Is.EqualTo(32));
                for (var sourceIndex = 0; sourceIndex < fixture.Sources.Length; sourceIndex++)
                {
                    AssertNormalized(fixture.Sources[sourceIndex]);
                }

                DisposeBound(fixture, manager);
            }
        }

        [Test]
        public void Recovery_Transient2DCapacity_NormalizesAllThirtyTwoSources()
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                var oneShot = fixture.CreatePlaybackEvent(380);
                fixture.SetEvents(oneShot);
                var manager = fixture.CreateReadyManager(out _);
                fixture.DirtyAllSources(oneShot.GetClip(0));
                var observed = false;
                fixture.Mixer.OnBeforeMixerOperation = () =>
                {
                    if (observed)
                    {
                        return;
                    }

                    observed = true;
                    Assert.That(fixture.Sources.Length, Is.EqualTo(32));
                    for (var sourceIndex = 0; sourceIndex < fixture.Sources.Length; sourceIndex++)
                    {
                        AssertNormalized(fixture.Sources[sourceIndex]);
                    }
                };

                fixture.Host.RecordAudioConfigurationChanged(true);
                fixture.Host.ConsumePendingAudioConfigurationChanges();
                fixture.Mixer.OnBeforeMixerOperation = null;

                Assert.That(observed, Is.True);
                DisposeBound(fixture, manager);
            }
        }

        [Test]
        public void Dispose_Transient2DCapacity_ReleasesBankForNewManager()
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                var events = SaturateEvents(fixture, 420);
                var manager = fixture.CreateReadyManager(out _);
                StartSaturatedSession(manager, events, Time.realtimeSinceStartupAsDouble + 0.1d);

                DisposeBound(fixture, manager);

                for (var sourceIndex = 0; sourceIndex < fixture.Sources.Length; sourceIndex++)
                {
                    AssertNormalized(fixture.Sources[sourceIndex]);
                }

                Assert.That(fixture.Create(out var next).Success, Is.True);
                next.Dispose();
            }
        }

        [Test]
        public void Play_Transient2DCapacity_SaturatedWorkloadAllocatesNothing()
        {
            using (var fixture = new SessionFixture(transient2DCount: 12))
            {
                var events = new OrpheusAudioEvent[13];
                for (var index = 0; index < 10; index++)
                {
                    events[index] = fixture.CreatePlaybackEvent(
                        (ushort)(400 + index),
                        priority: 200,
                        category: OrpheusCategory.SfxWorld,
                        polyphonyCap: 2);
                }

                events[10] = fixture.CreatePlaybackEvent(410, priority: 200, polyphonyCap: 2);
                events[11] = fixture.CreatePlaybackEvent(411, priority: 200, polyphonyCap: 2);
                events[12] = fixture.CreatePlaybackEvent(
                    412,
                    priority: 100,
                    category: OrpheusCategory.SfxCombat,
                    polyphonyCap: 4);
                fixture.SetEvents(events);
                var manager = fixture.CreateReadyManager(out _);
                var realtime = Time.realtimeSinceStartupAsDouble;
                manager.Tick(realtime, 0f);
                FillTwelve(manager);
                manager.Tick(realtime + 0.05d, 0.05f);
                manager.Play(new OrpheusAudioKey(412));
                manager.Tick(realtime + 0.065d, 0.015f);
                manager.Tick(realtime + 0.115d, 0.05f);

                var tickTime = realtime + 0.115d;
                var before = GC.GetAllocatedBytesForCurrentThread();
                FillTwelve(manager);
                manager.Play(new OrpheusAudioKey(412));
                for (var frame = 0; frame < 60; frame++)
                {
                    tickTime += 1d / 60d;
                    manager.Tick(tickTime, 1f / 60f);
                    manager.LateTick();
                }

                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;

                Assert.That(manager.TryGetDiagnostics(out var diagnostics), Is.True);
                Assert.That(diagnostics.Transient2DActiveCount, Is.EqualTo(12));
                Assert.That(diagnostics.Counters.Stolen, Is.GreaterThanOrEqualTo(2));
                Assert.That(diagnostics.Counters.PoolCapacityRejected, Is.GreaterThan(0));
                Assert.That(bytes, Is.Zero);
                DisposeBound(fixture, manager);
            }
        }

        private static void FillTwelve(OrpheusAudioManager manager)
        {
            for (var index = 0; index < 12; index++)
            {
                manager.Play(new OrpheusAudioKey((ushort)(400 + index)));
            }
        }

        // Ten non-UI and two UI one-shots, plus BGM, Profile Ambience and one Global Loop.
        private static OrpheusAudioEvent[] SaturateEvents(SessionFixture fixture, ushort firstKey)
        {
            var events = new OrpheusAudioEvent[15];
            for (var index = 0; index < 12; index++)
            {
                events[index] = fixture.CreatePlaybackEvent(
                    (ushort)(firstKey + index),
                    category: index < 10 ? OrpheusCategory.SfxWorld : OrpheusCategory.SfxUi);
            }

            events[12] = fixture.CreateBgmEvent((ushort)(firstKey + 12));
            events[13] = fixture.CreateProfileAmbienceEvent((ushort)(firstKey + 13));
            events[14] = fixture.CreateGlobalLoopEvent((ushort)(firstKey + 14));
            fixture.SetEvents(events);
            return events;
        }

        private static void StartSaturatedSession(
            OrpheusAudioManager manager,
            OrpheusAudioEvent[] events,
            double realtime)
        {
            manager.ApplyProfile(new OrpheusAudioProfileIntent(
                1,
                OrpheusBaseState.Peace,
                events[12].Key,
                events[13].Key));
            manager.PlayLoop(events[14].Key);
            manager.Tick(realtime, 0f);
            manager.Tick(realtime + 0.5d, 0.5f);
            for (var index = 0; index < 12; index++)
            {
                manager.Play(events[index].Key);
            }
        }
    }
}
