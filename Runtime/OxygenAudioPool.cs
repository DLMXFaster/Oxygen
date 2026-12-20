using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// A small AudioSource pool for Sound.Play. Vanilla creates a new GameObject + AudioSource for
    /// every sound and destroys it when the clip ends; footsteps, fluid flow, gore and UI sounds
    /// produce a lot of garbage that way.
    /// </summary>
    internal static class OxygenAudioPool
    {
        private static readonly Queue<OxygenPooledAudio> Pool = new Queue<OxygenPooledAudio>();
        private static GameObject poolRoot;

        private static void EnsureRoot()
        {
            if (poolRoot != null) return;
            poolRoot = new GameObject("Oxygen_AudioPool");
            Object.DontDestroyOnLoad(poolRoot);
        }

        internal static AudioSource Play(AudioClip clip, Vector2 pos, bool twoDimensional, bool pitchShift,
            Transform follow, float volume, float pitch, bool noReverb, bool ignoreMixer)
        {
            if (clip == null) return null;

            EnsureRoot();

            OxygenPooledAudio pooled = null;
            while (Pool.Count > 0)
            {
                pooled = Pool.Dequeue();
                if (pooled != null && pooled.Source != null) break;
                pooled = null;
            }

            if (pooled == null)
            {
                var go = new GameObject("a");
                AudioSource created = go.AddComponent<AudioSource>();
                pooled = go.AddComponent<OxygenPooledAudio>();
                pooled.Source = created;
            }

            AudioSource source = pooled.Source;
            if (source == null)
            {
                Object.Destroy(pooled.gameObject);
                return null;
            }

            GameObject sourceGo = source.gameObject;
            pooled.NotifyPlayed();

            sourceGo.SetActive(true);

            // Active, non-following sources belong to the current scene (destroyed on scene change),
            // exactly like the vanilla object. Idle sources live under the persistent pool root.
            sourceGo.transform.SetParent(null, true);
            sourceGo.transform.position = pos;
            if (follow != null)
                sourceGo.transform.SetParent(follow, true);

            source.pitch = pitchShift ? Random.Range(pitch - 0.15f, pitch + 0.15f) : pitch;
            source.spatialBlend = twoDimensional ? 0f : 1f;
            source.dopplerLevel = 0f;

            WorldGeneration world = WorldGeneration.world;
            source.outputAudioMixerGroup = world != null && !ignoreMixer ? world.soundMixerGroup : null;

            source.volume = volume;
            source.clip = clip;
            source.bypassReverbZones = noReverb;
            source.PlayOneShot(clip);
            return source;
        }

        internal static void Release(OxygenPooledAudio pooled)
        {
            if (pooled == null) return;
            AudioSource source = pooled.Source;
            if (source == null)
            {
                Object.Destroy(pooled.gameObject);
                return;
            }

            source.Stop();
            source.clip = null;

            GameObject go = source.gameObject;
            int max = OxygenConfig.MaxPooledAudio != null ? OxygenConfig.MaxPooledAudio.Value : 64;
            if (max <= 0 || Pool.Count >= max || poolRoot == null)
            {
                Object.Destroy(go);
                return;
            }

            go.transform.SetParent(poolRoot.transform, false);
            go.SetActive(false);
            Pool.Enqueue(pooled);
        }
    }

    public sealed class OxygenPooledAudio : MonoBehaviour
    {
        internal AudioSource Source;
        private int activeFromFrame;

        private void Awake()
        {
            if (Source == null) Source = GetComponent<AudioSource>();
        }

        internal void NotifyPlayed()
        {
            activeFromFrame = Time.frameCount;
        }

        private void Update()
        {
            if (Time.frameCount <= activeFromFrame) return;
            if (Source != null && !Source.isPlaying)
            {
                OxygenAudioPool.Release(this);
            }
        }
    }

    /// <summary>Weak cache for Sound.Play(string) clip lookups.</summary>
    internal static class SoundClipCache
    {
        private static readonly ConcurrentDictionary<string, System.WeakReference<AudioClip>> Cache =
            new ConcurrentDictionary<string, System.WeakReference<AudioClip>>();

        internal static AudioClip Get(string name)
        {
            if (name == null) name = string.Empty;

            System.WeakReference<AudioClip> weak;
            if (Cache.TryGetValue(name, out weak))
            {
                AudioClip cached;
                if (weak.TryGetTarget(out cached) && cached != null)
                    return cached;
            }

            AudioClip loaded = Resources.Load<AudioClip>("Sounds/" + name);
            if (loaded != null)
                Cache[name] = new System.WeakReference<AudioClip>(loaded);
            return loaded;
        }
    }
}
