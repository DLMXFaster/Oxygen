using System;
using HarmonyLib;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// Routes every Sound.Play(AudioClip, ...) call through the reusable AudioSource pool.
    /// </summary>
    [HarmonyPatch(typeof(Sound), nameof(Sound.Play), new[]
    {
        typeof(AudioClip), typeof(Vector2), typeof(bool), typeof(bool), typeof(Transform),
        typeof(float), typeof(float), typeof(bool), typeof(bool)
    })]
    internal static class SoundPlayClipPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(AudioClip clip, Vector2 pos, bool twoDimensional, bool pitchShift,
            Transform follow, float volume, float pitch, bool noReverb, bool ignoreMixer,
            ref AudioSource __result)
        {
            if (OxygenConfig.PoolAudio == null || !OxygenConfig.PoolAudio.Value) return true;
            __result = OxygenAudioPool.Play(clip, pos, twoDimensional, pitchShift, follow, volume, pitch,
                noReverb, ignoreMixer);
            return false;
        }
    }

    /// <summary>
    /// Avoids the "Sounds/" + clip concatenation and the repeated Resources.Load lookup for the
    /// string overload, then reuses the AudioClip overload (and its pool).
    /// </summary>
    [HarmonyPatch(typeof(Sound), nameof(Sound.Play), new[]
    {
        typeof(string), typeof(Vector2), typeof(bool), typeof(bool), typeof(Transform),
        typeof(float), typeof(float), typeof(bool), typeof(bool)
    })]
    internal static class SoundPlayStringPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(string clip, Vector2 pos, bool twoDimensional, bool pitchShift,
            Transform follow, float volume, float pitch, bool noReverb, bool ignoreMixer,
            ref AudioSource __result)
        {
            bool pool = OxygenConfig.PoolAudio != null && OxygenConfig.PoolAudio.Value;
            bool cache = OxygenConfig.CacheSoundClips != null && OxygenConfig.CacheSoundClips.Value;
            if (!pool && !cache) return true;

            AudioClip audioClip = cache
                ? SoundClipCache.Get(clip)
                : Resources.Load<AudioClip>("Sounds/" + clip);

            __result = pool
                ? OxygenAudioPool.Play(audioClip, pos, twoDimensional, pitchShift, follow, volume, pitch,
                    noReverb, ignoreMixer)
                : Sound.Play(audioClip, pos, twoDimensional, pitchShift, follow, volume, pitch, noReverb,
                    ignoreMixer);
            return false;
        }
    }
}
