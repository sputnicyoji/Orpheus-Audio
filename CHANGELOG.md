# Changelog

## [0.5.1] - 2026-12-14

- A transient one-shot stopped by `StopAll` no longer counts toward its key's
  polyphony while it fades through its `15 ms` declick
  ([issue 24](https://github.com/sputnicyoji/Orpheus-Audio/issues/24)).
  `StopAll` followed by `Play` or `PlayAt` of the same key, in the same frame or
  during the declick, is no longer rejected as `polyphonyRejected` at
  polyphony cap `1`, so a cap of `2` is no longer needed for stop-then-replay.
  Cooldown and the other admission stages still apply. The stopped slot still occupies its Source, and in the 2D
  bank its non-UI slot, until the declick ends, so the replay needs a free
  legal slot or an ordinary steal victim. A slot fading because it was stolen
  still counts for its key. Public API, serialized asset ABI and generated-key
  shape are unchanged.

## [0.5.0] - 2026-12-09

- Added `OrpheusAudioProfileIntent` 5-argument constructor and
  `PlayBgmOnce` property (`false` by default via the 4-argument constructor),
  plus `OrpheusAudioDiagnostics.BgmEnded` backed by `Reserved0` bit `0` without
  changing the `224`-byte diagnostics layout or `SerializationAbi.v1`
  ([issue 22](https://github.com/sputnicyoji/Orpheus-Audio/issues/22)).
  Play-once BGM tracks configure `loop = false`, release their source and raise
  `BgmEnded` upon natural completion, drain any remaining crossfade outgoing tail
  before asserting `BgmEnded`, and never restart across Transport Suspension or
  Configuration Recovery until the desired BGM changes or `PlayBgmOnce` switches
  back to `false`.

## [0.4.0] - 2026-12-03

- Added `OrpheusSuspensionReason.HostSuspended` (`8`) and
  `OrpheusAudioManager.SetHostSuspended(bool)` so Host Composition Roots can
  suspend and resume transport across external audio interruptions and ad
  overlays without mutating User Gains or writing `AudioListener.pause`.
- Allowed `CompressedInMemory` clip import settings for `BuildTargetGroup.WebGL`
  across Validator and Authoring preflight (while keeping `Standalone` and
  `Android` unchanged), and enabled `StandaloneOSX` and `WebGL` targets in the
  Editor authoring menu and batch runner (runtime playback on those platforms
  remains unverified until supported by device evidence).
- Added `Runtime/link.xml` preserving `Orpheus.Audio` and `Orpheus.Audio.Core`
  under managed code stripping, and anchored relative `Assets/...` filesystem
  operations in Editor key projection and validation to the Unity project root.
- Normalized and cleared BGM and Profile Ambience persistent directors
  immediately on `Transport Suspension` (or when an invalid target is committed
  while suspended), preventing a stopped persistent track from unpausing at
  full authored volume and replaying its fade-out on resume.
- Counted the birth grace of a one-shot that starts as a pending
  replacement from the acceptance of its request, including its `15 ms`
  declick
  ([issue 20](https://github.com/sputnicyoji/Orpheus-Audio/issues/20)).
  A polyphony cap `1` key retriggered at least `50 ms` of active time apart
  now replaces its previous instance on every request its cooldown admits.
  Before, the request after each replacement could be rejected at about
  `67 ms` spacing. Such a replacement also becomes an ordinary steal victim
  sooner, by the time its declick took: at least `15 ms`, and a whole Tick
  (about `33 ms` at `30` fps) when one Tick covers the declick. The `50 ms`
  grace, the declick length and logical completion are unchanged.
- Added configurable two-dimensional transient capacity
  ([issue 19](https://github.com/sputnicyoji/Orpheus-Audio/issues/19)). A
  Runtime Host prefab may author `4..12` `OneShot2D_` Sources, so its Source
  Bank holds `20 + N` Sources. Two of the `N` slots stay reserved for `SfxUi`,
  and non-UI `Play` requests may occupy `N - 2`. `voiceBudgetDegraded` now
  compares the real voice count with `20 + N`. Both samples keep `N = 4`,
  which behaves exactly as before. `N` in `5..12` is covered by automated
  Editor tests only. A prefab with `N > 4` fails `Create` with
  `InvalidSourceBank` on `0.3.x`. Serialized asset ABI and generated-key shape
  are unchanged.
- Fixed one-shots requested earlier in a frame than the Runtime Host's Tick
  (from a script ordered before the Runtime Host, `FixedUpdate`, or a physics
  or input callback) being charged that whole frame. After a frame longer than
  the clip, the voice ended in the frame it started and was never heard
  ([issue 18](https://github.com/sputnicyoji/Orpheus-Audio/issues/18)). That
  Tick no longer ages such a one-shot. Requests made after the Tick are timed
  as before.
- Moved exact Unity 6000 Windows Editor automated compatibility from
  `6000.3.12f1` to `6000.3.13f1`. This release does not verify `6000.3.12f1`.
  Unity `2022.3.62f2c1` remains the minimum and primary validation host, and
  Unity 6000 Windows Standalone remains not re-certified.

## [0.3.6] - 2026-12-02

- Moved the PlayMode test fixture mixer out of `Tests/Fixtures/Resources`, so
  Host player builds no longer ship `OrpheusAudioTest.mixer`. Tests now load it
  through the Editor asset database.
- Cached the Transient 3D source `Transform` references for the session,
  removing a per-play `AudioSource.transform` lookup on the 3D path.
- Kept public API, serialized asset ABI, generated-key shape, runtime
  behavior, and every platform support claim unchanged.

## [0.3.5] - 2026-09-28

- Removed the package-root `Documentation~.meta` and `Samples~.meta` files.
  Unity never imports folders whose names end in `~`, so every consumer logged
  a missing-folder metadata warning whenever the package resolved.
- Kept public API, serialized asset ABI, generated-key shape, Runtime and
  Editor code, sample code, and every platform support claim unchanged.

## [0.3.4] - 2026-09-01

- Added exact Unity `6000.3.12f1` Windows Editor automated compatibility.
- Preserved Unity `2022.3.62f2c1` as the minimum and primary validation host.
- Fixed Authoring Catalog reference materialization across both exact Unity
  versions without changing public API, serialized asset ABI, generated-key
  shape, runtime behavior, or hot-path allocation.
- Kept the existing Unity 2022 Windows Standalone support claim unchanged.
  Unity 6000 Windows Standalone was not re-certified by this release.
- Kept Android Experimental and all other platform boundaries unchanged.

## [0.3.3] - 2026-07-30

- Added a discoverable M1 authoring quickstart to the package README and
  manual.
- Documented enrollment prerequisites, exact generated output and commit
  closure, tracked-orphan safety, batch exit codes, and fail-closed build
  behavior.
- Clarified the public Editor authoring ABI types without changing public API,
  serialized asset ABI, runtime behavior, or platform support.

## [0.3.2] - 2026-07-30

- Raised the transient Audio Event clip-count ceiling from `8` to `16` for
  `OneShot2D` and `OneShot3D`.
- Kept persistent `GlobalLoop2D`, `Bgm`, and `ProfileAmbience` Events at
  exactly one Clip.
- Changed no public API, serialized asset ABI, generated-key shape, existing
  clip-selection sequence, or platform support claim.

## [0.3.1] - 2026-07-30

- Bounded successful authoring transaction journal retention to one terminal
  record between compiler invocations.
- Pruned strictly validated `Committed` and `RolledBack` journals during
  recovery while preserving `RollbackFailed`, foreign, and reparse-point
  evidence fail-closed.

## [0.3.0] - 2026-07-30

- Added public Editor-only Audio Module Recipe and Audio Authoring Profile
  assets.
- Added deterministic Analyze, explicit enrollment acceptance, transactional
  Compile, ownership, closure, and machine-report workflows.
- Added Manifest-authored same-ID symbol rename support. Generated source and
  Event paths change while Audio Key identity, numeric value, and Event GUID
  remain stable.
- Added repeat-run, rollback recovery, `1024`-key compiler, and clean-consumer
  authoring evidence.
- Kept compiler orchestration internal and retained existing runtime behavior
  and platform support claims.

## [0.2.2] - 2026-07-28

- Corrected Settings duration documentation to the enforced `0.015s..5s`
  range.
- Clarified that Playback Ready does not include per-Clip load state.
- Corrected runtime error ownership for Mixer and Clip validation failures.
- Replaced an invalid generated-key declaration example and documented public
  enum sentinels.
- Added the Unity Git dependency prerequisite.

## [0.2.1] - 2026-07-28

- Added copy-ready Git installation, public API, diagnostics, troubleshooting,
  upgrading, and complete Composition Root documentation.
- Added Package Manager author metadata.
- Added the MIT license and public package-root distribution metadata.

## [0.2.0] - 2026-07-27

- Completed the Audio Core v1 runtime, pure policy, Editor validation, build
  lint, diagnostics, and Windows support evidence.
- Declared Public Contract v1 for the Factory, Manager, Bridge, Host asset, and
  generated Audio Key surfaces. Added deterministic public API, serialization
  ABI, and generated-source baselines.
- Internalized authoring, Catalog lookup, clip-selection, and runtime policy
  types that were never supported consumer APIs.
- Added package onboarding documentation for installation, content authoring,
  validation, runtime integration, and failure diagnosis.
- Added the `Playable One Shot` sample with one validated Audio Event and a
  deterministic audible cue.
- Retained `Minimal Setup` as the intentionally empty lifecycle sample.
- Classified Android as Experimental pending complete multi-device closing
  evidence. Windows Editor and Windows Standalone remain Supported.

## [0.1.0] - 2026-07-16

- Added the initial embedded UPM package scaffold.
- Added separate runtime and pure-policy assembly definitions.
