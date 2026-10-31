# Legacy typing sound compatibility

[中文](../../../zh/systems/audio/legacy-typing-sound.md) · **English**

## Current Behavior

Dialogue does not play keyboard typing sounds, including during character-by-character text display, when TTS is disabled, or when speech fails. Cloud speech failures fall back to Kokoro under the rules in [Dialogue TTS](cloud-dialogue.md); if local speech is also unavailable, only text is shown. The visual typewriter animation remains enabled.

## Why the Script Remains

[DialogueTypingSfx.cs](../../../../Assets/Scripts/Audio/DialogueTypingSfx.cs) retains serialized fields and public methods referenced by older scenes, Prefabs, and Editor tools, preventing Missing Script errors and lost references.

- `Awake` clears `fallbackTypingActive` and disables the component.
- `SetFallbackTypingActive` always sets the legacy state to false.
- `PlayFallbackCue` is a no-op.
- The component does not install itself automatically, poll characters, or call `PlayOneShot`. It also does not delete or stop existing AudioSource references, protecting other manual bindings.

Legacy serialized typing-sound settings retained in `DialogueTtsController` are compatibility fields only; they do not participate in playback or volume ducking. Silence alone is not a reason to delete this script or remove legacy bindings in bulk.

## Verification

Verify there are no keyboard sounds during normal speech, with TTS disabled, while offline, after a cloud timeout, or when local speech is unavailable. An old component saved with `fallbackOnly=false`, or an old event invoking `PlayFallbackCue`, must remain silent. Yarn text, the typewriter animation, and dialogue advancement should continue normally.
