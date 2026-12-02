using UnityEngine.Audio;

namespace Orpheus.Audio.Tests
{
    internal static class OrpheusAudioTestMixer
    {
        // Kept out of Resources so the fixture never ships in Host player builds.
        internal const string Path = "Packages/com.orpheus.audio/Tests/Fixtures/OrpheusAudioTest.mixer";

        internal static AudioMixer Load()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioMixer>(Path);
#else
            return null;
#endif
        }
    }
}
