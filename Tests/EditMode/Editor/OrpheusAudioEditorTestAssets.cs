using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Orpheus.Audio.Editor.Tests
{
    internal static class OrpheusAudioEditorTestAssets
    {
        internal const string MixerPath =
            "Packages/com.orpheus.audio/Tests/Fixtures/OrpheusAudioTest.mixer";
        internal const string EmptyScenePath =
            "Packages/com.orpheus.audio/Tests/EditMode/Editor/Fixtures/EmptyListener.unity";

        internal static void ConfigureValidSettings(
            OrpheusAudioSettings settings,
            AudioMixer mixer = null,
            bool resolveFromSubAssets = false)
        {
            if (settings == null)
            {
                return;
            }

            mixer = mixer == null
                ? AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath)
                : mixer;
            Assert.That(mixer, Is.Not.Null);
            var assets = resolveFromSubAssets
                ? AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(mixer))
                : null;

            SetSerializedReference(settings, "_mixer", mixer);
            SetGroup(settings, mixer, assets, "_master", "Master");
            SetGroup(settings, mixer, assets, "_musicUser", "Music_User");
            SetGroup(settings, mixer, assets, "_musicState", "Music_State");
            SetGroup(settings, mixer, assets, "_sfxCombatUser", "SFX_Combat_User");
            SetGroup(settings, mixer, assets, "_sfxCombatState", "SFX_Combat_State");
            SetGroup(settings, mixer, assets, "_sfxWorldUser", "SFX_World_User");
            SetGroup(settings, mixer, assets, "_sfxWorldState", "SFX_World_State");
            SetGroup(settings, mixer, assets, "_sfxUiUser", "SFX_UI_User");
            SetGroup(settings, mixer, assets, "_sfxUiState", "SFX_UI_State");
            SetGroup(settings, mixer, assets, "_ambienceUser", "Ambience_User");
            SetGroup(settings, mixer, assets, "_ambienceState", "Ambience_State");
            SetSerializedReference(settings, "_peace", FindSnapshot(mixer, assets, "Peace"));
            SetSerializedReference(settings, "_combat", FindSnapshot(mixer, assets, "Combat"));
            SetSerializedReference(settings, "_menu", FindSnapshot(mixer, assets, "Menu"));
            SetSerializedReference(settings, "_pause", FindSnapshot(mixer, assets, "Pause"));
        }

        // Layout oracle computed independently of the production bank constants:
        // 3D 12, 2D N, BGM 2, Profile Ambience 2, Global Loop 4.
        internal static AudioSource[] CreateSourceLeaves(Transform parent, int transient2DCount = 4)
        {
            var sources = new AudioSource[20 + transient2DCount];
            for (var index = 0; index < sources.Length; index++)
            {
                var leaf = new GameObject(ExpectedSourceName(index, transient2DCount));
                leaf.transform.SetParent(parent, false);
                var source = leaf.AddComponent<AudioSource>();
                source.playOnAwake = false;
                sources[index] = source;
            }

            return sources;
        }

        internal static void SetBankSources(
            OrpheusAudioSourceBank bank,
            AudioSource[] sources,
            int oneShot3DCount = 12,
            int transient2DCount = 4)
        {
            var bgmOffset = 12 + transient2DCount;
            OrpheusAudioEditorContractTests.SetField(
                bank, "_oneShot3D", sources.Take(oneShot3DCount).ToArray());
            OrpheusAudioEditorContractTests.SetField(
                bank, "_oneShot2D", sources.Skip(12).Take(transient2DCount).ToArray());
            OrpheusAudioEditorContractTests.SetField(
                bank, "_bgm", sources.Skip(bgmOffset).Take(2).ToArray());
            OrpheusAudioEditorContractTests.SetField(
                bank, "_profileAmbience", sources.Skip(bgmOffset + 2).Take(2).ToArray());
            OrpheusAudioEditorContractTests.SetField(
                bank, "_globalLoop", sources.Skip(bgmOffset + 4).Take(4).ToArray());
        }

        internal static GameObject GetOrCreateValidRuntimeHostPrefab(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                return existing;
            }

            var root = new GameObject("OrpheusRuntimeHost");
            try
            {
                var host = root.AddComponent<OrpheusAudioRuntimeHost>();
                var bank = root.AddComponent<OrpheusAudioSourceBank>();
                SetBankSources(bank, CreateSourceLeaves(root.transform));
                OrpheusAudioEditorContractTests.SetField(host, "_sourceBank", bank);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                Assert.That(prefab, Is.Not.Null);
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        internal static SceneAsset CopyEmptyScene(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            if (existing != null)
            {
                return existing;
            }

            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(EmptyScenePath), Is.Not.Null);
            Assert.That(AssetDatabase.CopyAsset(EmptyScenePath, path), Is.True);
            return AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        }

        private static void SetGroup(
            OrpheusAudioSettings settings,
            AudioMixer mixer,
            UnityEngine.Object[] assets,
            string fieldName,
            string groupName)
        {
            var matches = assets == null
                ? mixer.FindMatchingGroups(string.Empty)
                    .Where(group => string.Equals(group.name, groupName, StringComparison.Ordinal))
                    .ToArray()
                : assets.OfType<AudioMixerGroup>()
                    .Where(group => string.Equals(group.name, groupName, StringComparison.Ordinal))
                    .ToArray();
            Assert.That(matches.Length, Is.EqualTo(1), groupName);
            SetSerializedReference(settings, fieldName, matches[0]);
        }

        private static AudioMixerSnapshot FindSnapshot(
            AudioMixer mixer,
            UnityEngine.Object[] assets,
            string name)
        {
            return assets == null
                ? mixer.FindSnapshot(name)
                : assets.OfType<AudioMixerSnapshot>().Single(
                    snapshot => string.Equals(snapshot.name, name, StringComparison.Ordinal));
        }

        private static void SetSerializedReference(
            UnityEngine.Object target,
            string fieldName,
            UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(fieldName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string ExpectedSourceName(int index, int transient2DCount)
        {
            var bgmOffset = 12 + transient2DCount;
            if (index < 12)
            {
                return "OneShot3D_" + index.ToString("00");
            }

            if (index < bgmOffset)
            {
                return "OneShot2D_" + (index - 12).ToString("00");
            }

            if (index < bgmOffset + 2)
            {
                return "Bgm_" + (index - bgmOffset).ToString("00");
            }

            if (index < bgmOffset + 4)
            {
                return "ProfileAmbience_" + (index - bgmOffset - 2).ToString("00");
            }

            return "GlobalLoop_" + (index - bgmOffset - 4).ToString("00");
        }
    }
}
