# Upgrading

Orpheus is pre-`1.0`. Pin an immutable release tag or full commit SHA and read
the [Changelog](../CHANGELOG.md) before changing the dependency.

## Compatibility policy

- Package `0.5.x` declares Public Contract v1.
- `0.5.x` permits compatible fixes.
- Public Contract v1 members are not removed or changed incompatibly before
  `1.0.0`.
- Serialized asset field identities and generated-key shape are part of the
  contract.
- Internal policy types are not consumer APIs.

Compatibility is enforced by:

```text
Tests/Baselines/PublicApi.v1.txt
Tests/Baselines/SerializationAbi.v1.txt
Tests/Baselines/GeneratedKeys.v1.golden.cs.txt
```

## Standard upgrade

1. Commit the consuming project.
2. Update the pinned tag or full commit SHA.
3. Wait for Package Manager resolution and script compilation.
4. Read `CHANGELOG.md` for the selected version range.
5. Regenerate typed keys from the active Key Manifest.
6. Run `Tools > Orpheus > Validate Audio Profiles`.
7. Run EditMode, PlayMode, and the imported sample smoke tests.
8. Verify supported target platforms before release.

Do not rewrite package-owned serialized fields through reflection.

## `0.5.0` to `0.5.1`

`0.5.1` is a compatible fix release. No public member, serialized asset field
or generated-key shape changes, and no asset migration or key regeneration is
required.

Behavior change to review:

- A transient one-shot stopped by `StopAll` no longer counts toward its key's
  polyphony while it fades through its `15 ms` declick. `StopAll` followed by
  `Play` or `PlayAt` of the same key, in the same frame or during the declick,
  is no longer rejected as `polyphonyRejected` at polyphony cap `1`. Cooldown
  and the other admission stages still apply. The stopped Source, and in the
  2D bank its non-UI slot, stay occupied until the declick ends, so the replay
  still needs a free legal slot or an ordinary steal victim.
- A Host that raised polyphony caps to `2` only to replay a key right after
  `StopAll` can return them to `1`.

## `0.4.0` to `0.5.0`

`0.5.0` is an additive minor release. Its API additions are:

- `OrpheusAudioProfileIntent` adds a 5-argument constructor taking
  `bool playBgmOnce` plus the read-only `PlayBgmOnce` property (the existing
  4-argument constructor stays unchanged and defaults `PlayBgmOnce` to
  `false`).
- `OrpheusAudioDiagnostics` preserves its `224`-byte sequential layout and
  all 31 public fields, and adds `public bool BgmEnded` backed by `Reserved0`
  bit `0`.

Play-once BGM tracks configure `source.loop = false`, normalize and release
their Owned Source on natural completion, drain any remaining crossfade
outgoing tail before asserting `BgmEnded`, and preserve `BgmEnded` without
restarting across `Transport Suspension` or `Configuration Recovery` until the
desired BGM key changes, `StopAll(Music|Master)` clears it, or `PlayBgmOnce`
switches back to `false`.

No public member is removed or changed. Serialized asset ABI and
generated-key shape remain unchanged, and no asset migration or key
regeneration is required. Reimported Package Manager samples appear under the
versioned `0.5.0` sample directory.

## `0.3.6` to `0.4.0`

`0.4.0` is a minor release. Its only API change is additive:
`OrpheusSuspensionReason.HostSuspended` and
`OrpheusAudioManager.SetHostSuspended(bool)` let the Host Composition Root
suspend and resume transport across external audio interruptions and ad
overlays. No public member is removed or changed. Serialized asset ABI and
generated-key shape do not change, and no asset migration or key
regeneration is required.

A Runtime Host prefab may now author `4..12` two-dimensional transient
Sources, so its Source Bank holds `20 + N` Sources. Both samples keep
`N = 4`, and every prefab valid under `0.3.x` behaves exactly as before. To
add Sources, follow
[Runtime Host and Listener Scenes](authoring-and-validation.md#runtime-host-and-listener-scenes).
`N` in `5..12` is covered by automated Editor tests only. It has no Windows
Standalone, Android, or Audio Profiler evidence. A prefab with `N > 4`
requires `0.4.0` or later; `0.3.x` rejects it with `InvalidSourceBank`.

Behavior changes to review:

- A one-shot requested earlier in a frame than the Runtime Host's Tick is no
  longer charged that whole frame. Requests made after the Tick are timed as
  before.
- A one-shot that starts as a pending replacement counts its birth grace from
  the acceptance of its request, including its declick. A polyphony cap `1`
  key retriggered at least `50 ms` apart now replaces its previous instance
  on every request its cooldown admits.
- A BGM or Profile Ambience director fading out to silence is cleared at
  once when Transport Suspension starts, and so is one told to stop while
  suspended. The track no longer resumes at full volume and fades out again.

Build and authoring additions:

- `Runtime/link.xml` preserves `Orpheus.Audio` and `Orpheus.Audio.Core` under
  managed code stripping.
- Editor key projection and validation anchor relative `Assets/...` paths to
  the Unity project root.
- Validation accepts `CompressedInMemory` clips for `BuildTargetGroup.WebGL`,
  and the authoring menu and batch runner accept `StandaloneOSX` and `WebGL`.
  Runtime playback on macOS and WebGL remains unsupported.

Exact Unity 6000 Windows Editor automated compatibility moves from
`6000.3.12f1` to `6000.3.13f1`. A Unity 6000 Host should use `6000.3.13f1`;
`0.4.0` does not verify `6000.3.12f1`.

Reimported Package Manager samples appear under the versioned `0.4.0` sample
directory.

## `0.3.5` to `0.3.6`

Player builds no longer include `OrpheusAudioTest.mixer`. The PlayMode test
fixture mixer moved out of a package `Resources` folder, so Unity stops packing
it into every consuming Host build. Transient 3D playback also caches each
source `Transform` once per session instead of reading it on every play. Public
API, serialized asset ABI, generated-key shape, Runtime behavior, and platform
support do not change.

No asset migration or key regeneration is required. Reimported Package Manager
samples appear under the versioned `0.3.6` sample directory.

## `0.3.4` to `0.3.5`

This is a package-metadata-only upgrade. It removes the package-root `.meta`
files of the hidden `Documentation~` and `Samples~` folders, which made Unity
log a missing-folder metadata warning whenever the package resolved. Public
API, serialized asset ABI, generated-key shape, Runtime behavior, and platform
support do not change.

No asset migration or key regeneration is required. Reimported Package Manager
samples appear under the versioned `0.3.5` sample directory.

## `0.3.3` to `0.3.4`

`0.3.4` adds exact Unity `6000.3.12f1` Windows Editor automated
compatibility. Unity `2022.3.62f2c1` remains the minimum and primary
validation host. Unity 6000 Windows Standalone was not re-certified.

Public API, serialized asset ABI, generated-key shape, Runtime behavior, and
Host asset shapes remain compatible. No asset migration is required. Reimport
Package Manager samples under the versioned `0.3.4` sample directory.

## `0.3.2` to `0.3.3`

This is a documentation-only upgrade. Runtime behavior, public API, serialized
asset ABI, generated-key compatibility, clip-count limits, and platform
support do not change.

No asset migration or key regeneration is required. Reimported Package Manager
samples appear under the versioned `0.3.3` sample directory.

## `0.3.1` to `0.3.2`

`0.3.2` raises the transient Audio Event clip-count ceiling from `8` to `16`.
`OneShot2D` and `OneShot3D` Events may reference up to sixteen unique Clips.
Persistent `GlobalLoop2D`, `Bgm`, and `ProfileAmbience` Events still require
exactly one Clip.

No public API, serialized asset ABI, generated-key shape, platform support
claim, or clip-selection sequence for existing content changes. Every Event
valid under `0.3.1` stays valid. An Event authored with nine or more Clips
requires `0.3.2` or later and is rejected by `0.3.1`.

## `0.3.0` to `0.3.1`

`0.3.1` bounds successful authoring transaction journal retention. The next
Compile removes strictly validated `Committed` and `RolledBack` journals before
starting a new transaction. `RollbackFailed`, malformed, foreign, and
reparse-point evidence remains fail-closed.

No public API, serialized asset ABI, generated-key shape, Runtime behavior, or
platform support claim changes.

## `0.2.2` to `0.3.0`

`0.3.0` adds the public Editor-only `OrpheusAudioModuleRecipe` and
`OrpheusAudioAuthoringProfile` asset contracts. Runtime behavior and existing
serialized Host assets remain compatible. Compiler orchestration, modes,
transactions, and reports remain internal.

To enroll existing manual content:

1. keep existing manual Events untouched;
2. create recipes and a separate generated root;
3. assign the Authoring Profile with an empty enrollment GUID;
4. Analyze and review the proposed Manifest baseline, ownership, and diff;
5. explicitly accept and compile enrollment;
6. review generated output, validate, run build lint, and commit recipes plus
   generated outputs together.

Enrollment has no v1 undo. A Manifest-authored same-ID symbol rename changes
the generated member and Event path without changing the numeric Audio Key or
Event GUID. No old-member alias is emitted.

## `0.2.1` to `0.2.2`

`0.2.2` corrects consumer documentation and immutable documentation links. It
does not change Public Contract v1, serialized asset ABI, generated-key shape,
or runtime behavior.

## `0.2.0` to `0.2.1`

`0.2.1` adds the MIT license, immutable public documentation links, and
consumer documentation. It does not change Public Contract v1 or serialized
asset ABI.

## `0.1.0` to `0.2.0`

`0.1.0` was an initial package scaffold. `0.2.0` is the first declared public
compatibility line.

The upgrade internalized authoring, Catalog lookup, clip selection, and
runtime policy types that were accidental exports. Consumer code must use:

- `OrpheusAudioFactory`;
- `OrpheusAudioManager`;
- typed or raw one-shot Bridges;
- public Host assets;
- generated `OrpheusAudioKeys`;
- public Core values referenced by those owners.

Remove direct uses of other Core policy types. Import the current sample,
compare the Host Composition Root and asset topology, regenerate keys, then
validate.

## Generated keys

Generation writes:

```text
Assets/OrpheusGenerated/Orpheus.Audio.Generated.asmdef
Assets/OrpheusGenerated/OrpheusAudioKeys.g.cs
```

Commit the generated projection with the Host project. Regenerate it whenever
the Manifest changes or after a package upgrade that changes the generator.

## Asset validation

Public Contract v1 freezes the serialized identity of supported Host assets.
A schema or validation failure is not repaired by editing YAML manually.

Use the current package Create Asset menus, sample assets, generator, and
validator. If a future release requires an asset migration, that release must
document the migration before the compatibility line changes.
