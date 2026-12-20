using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace Oxygen
{
    /// <summary>
    /// Weak cache in front of Resources.Load(string, Type). Every managed Resources.Load overload
    /// (including the generic ones) funnels through this two-argument method, so one small patch
    /// covers all resource lookups in the game and in other mods.
    /// </summary>
    internal static class OxygenResources
    {
        private struct ResourceKey : IEquatable<ResourceKey>
        {
            public readonly string Path;
            public readonly Type Type;

            public ResourceKey(string path, Type type)
            {
                Path = path;
                Type = type;
            }

            public bool Equals(ResourceKey other)
            {
                return ReferenceEquals(Path, other.Path) || string.Equals(Path, other.Path, StringComparison.Ordinal)
                    ? ReferenceEquals(Type, other.Type) || (Type != null && Type.Equals(other.Type))
                    : false;
            }

            public override bool Equals(object obj)
            {
                return obj is ResourceKey && Equals((ResourceKey)obj);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = Path != null ? Path.GetHashCode() : 17;
                    hash = (hash * 397) ^ (Type != null ? Type.GetHashCode() : 23);
                    return hash;
                }
            }
        }

        private static readonly ConcurrentDictionary<ResourceKey, WeakReference<UnityEngine.Object>> Cache =
            new ConcurrentDictionary<ResourceKey, WeakReference<UnityEngine.Object>>();

        internal static bool TryGet(string path, Type type, out UnityEngine.Object result)
        {
            result = null;
            if (string.IsNullOrEmpty(path)) return false;

            WeakReference<UnityEngine.Object> weak;
            if (!Cache.TryGetValue(new ResourceKey(path, type), out weak)) return false;

            UnityEngine.Object cached;
            if (weak != null && weak.TryGetTarget(out cached) && cached != null)
            {
                result = cached;
                return true;
            }
            return false;
        }

        internal static void Store(string path, Type type, UnityEngine.Object value)
        {
            if (string.IsNullOrEmpty(path) || value == null) return;
            Cache[new ResourceKey(path, type)] = new WeakReference<UnityEngine.Object>(value);
        }
    }
}
