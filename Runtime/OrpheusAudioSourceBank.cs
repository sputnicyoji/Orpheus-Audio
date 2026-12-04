using UnityEngine;
using Orpheus.Audio.Core;

namespace Orpheus.Audio
{
    public sealed class OrpheusAudioSourceBank : MonoBehaviour
    {
        internal const int Transient3DCount = 12;
        internal const int BgmCount = 2;
        internal const int ProfileAmbienceCount = 2;
        internal const int GlobalLoopCount = 4;
        // The 2D transient count N is the authored _oneShot2D length, captured once at Create.
        internal const int MinimumTransient2DCount = 4;
        internal const int MaximumTransient2DCount = 12;
        internal const int FixedSourceCount =
            Transient3DCount + BgmCount + ProfileAmbienceCount + GlobalLoopCount;

        private const int Transient3DOffset = 0;
        internal const int Transient2DOffset = Transient3DOffset + Transient3DCount;

        [SerializeField] private AudioSource[] _oneShot3D = new AudioSource[Transient3DCount];
        [SerializeField] private AudioSource[] _oneShot2D = new AudioSource[MinimumTransient2DCount];
        [SerializeField] private AudioSource[] _bgm = new AudioSource[BgmCount];
        [SerializeField] private AudioSource[] _profileAmbience = new AudioSource[ProfileAmbienceCount];
        [SerializeField] private AudioSource[] _globalLoop = new AudioSource[GlobalLoopCount];

        internal static int GetBgmOffset(int transient2DCount)
        {
            return Transient2DOffset + transient2DCount;
        }

        internal static int GetProfileAmbienceOffset(int transient2DCount)
        {
            return GetBgmOffset(transient2DCount) + BgmCount;
        }

        internal static int GetGlobalLoopOffset(int transient2DCount)
        {
            return GetProfileAmbienceOffset(transient2DCount) + ProfileAmbienceCount;
        }

        internal bool TryCapture(out AudioSource[] sources)
        {
            sources = null;
            if (!HasValidShape())
            {
                return false;
            }

            var captured = new AudioSource[FixedSourceCount + _oneShot2D.Length];
            var offset = 0;
            Copy(_oneShot3D, captured, ref offset);
            Copy(_oneShot2D, captured, ref offset);
            Copy(_bgm, captured, ref offset);
            Copy(_profileAmbience, captured, ref offset);
            Copy(_globalLoop, captured, ref offset);

            for (var sourceIndex = 0; sourceIndex < captured.Length; sourceIndex++)
            {
                var source = captured[sourceIndex];
                if (source == null || !HasExpectedName(sourceIndex, source.name))
                {
                    return false;
                }

                for (var previousIndex = 0; previousIndex < sourceIndex; previousIndex++)
                {
                    if (ReferenceEquals(captured[previousIndex], source))
                    {
                        return false;
                    }
                }
            }

            sources = captured;
            return true;
        }

        // Runs on the Tick path: compares lengths and references only, never names.
        internal OrpheusAudioDisableReason ValidateCapturedReferences(AudioSource[] expected)
        {
            if (expected == null || !HasValidShape() ||
                expected.Length != FixedSourceCount + _oneShot2D.Length)
            {
                return OrpheusAudioDisableReason.OwnedSourceReferenceChanged;
            }

            for (var sourceIndex = 0; sourceIndex < expected.Length; sourceIndex++)
            {
                if (expected[sourceIndex] == null)
                {
                    return OrpheusAudioDisableReason.OwnedSourceDestroyed;
                }
            }

            for (var sourceIndex = 0; sourceIndex < expected.Length; sourceIndex++)
            {
                var current = GetSource(sourceIndex);
                if (ReferenceEquals(current, null))
                {
                    continue;
                }

                for (var previousIndex = 0; previousIndex < sourceIndex; previousIndex++)
                {
                    if (ReferenceEquals(current, GetSource(previousIndex)))
                    {
                        return OrpheusAudioDisableReason.SourceBankDuplicateReference;
                    }
                }
            }

            for (var sourceIndex = 0; sourceIndex < expected.Length; sourceIndex++)
            {
                if (!ReferenceEquals(GetSource(sourceIndex), expected[sourceIndex]))
                {
                    return OrpheusAudioDisableReason.OwnedSourceReferenceChanged;
                }
            }

            return OrpheusAudioDisableReason.None;
        }

        private bool HasValidShape()
        {
            return _oneShot3D != null && _oneShot3D.Length == Transient3DCount &&
                   _oneShot2D != null && _oneShot2D.Length >= MinimumTransient2DCount &&
                   _oneShot2D.Length <= MaximumTransient2DCount &&
                   _bgm != null && _bgm.Length == BgmCount &&
                   _profileAmbience != null && _profileAmbience.Length == ProfileAmbienceCount &&
                   _globalLoop != null && _globalLoop.Length == GlobalLoopCount;
        }

        private static void Copy(AudioSource[] source, AudioSource[] destination, ref int offset)
        {
            for (var index = 0; index < source.Length; index++)
            {
                destination[offset++] = source[index];
            }
        }

        private AudioSource GetSource(int sourceIndex)
        {
            var bgmOffset = GetBgmOffset(_oneShot2D.Length);
            if (sourceIndex < Transient2DOffset)
            {
                return _oneShot3D[sourceIndex - Transient3DOffset];
            }

            if (sourceIndex < bgmOffset)
            {
                return _oneShot2D[sourceIndex - Transient2DOffset];
            }

            var profileAmbienceOffset = GetProfileAmbienceOffset(_oneShot2D.Length);
            if (sourceIndex < profileAmbienceOffset)
            {
                return _bgm[sourceIndex - bgmOffset];
            }

            var globalLoopOffset = GetGlobalLoopOffset(_oneShot2D.Length);
            if (sourceIndex < globalLoopOffset)
            {
                return _profileAmbience[sourceIndex - profileAmbienceOffset];
            }

            return _globalLoop[sourceIndex - globalLoopOffset];
        }

        private bool HasExpectedName(int sourceIndex, string actualName)
        {
            var bgmOffset = GetBgmOffset(_oneShot2D.Length);
            if (sourceIndex < Transient2DOffset)
            {
                return actualName == "OneShot3D_" + (sourceIndex - Transient3DOffset).ToString("00");
            }

            if (sourceIndex < bgmOffset)
            {
                return actualName == "OneShot2D_" + (sourceIndex - Transient2DOffset).ToString("00");
            }

            var profileAmbienceOffset = GetProfileAmbienceOffset(_oneShot2D.Length);
            if (sourceIndex < profileAmbienceOffset)
            {
                return actualName == "Bgm_" + (sourceIndex - bgmOffset).ToString("00");
            }

            var globalLoopOffset = GetGlobalLoopOffset(_oneShot2D.Length);
            if (sourceIndex < globalLoopOffset)
            {
                return actualName == "ProfileAmbience_" +
                       (sourceIndex - profileAmbienceOffset).ToString("00");
            }

            return actualName == "GlobalLoop_" + (sourceIndex - globalLoopOffset).ToString("00");
        }
    }
}
