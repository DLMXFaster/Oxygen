using System;
using System.Collections.Generic;

namespace Oxygen
{
    /// <summary>
    /// Caches WorldGeneration.runSettings lookups. The dictionary reference is replaced whenever a
    /// new run starts or a save is loaded; in-place value edits only happen before the dictionary is
    /// handed to the world, so the caches can safely follow the dictionary reference.
    /// </summary>
    internal static class RunSettingsCache
    {
        private static Dictionary<string, object> source;
        private static readonly Dictionary<string, float> FloatCache = new Dictionary<string, float>(64);
        private static readonly Dictionary<string, bool> BoolCache = new Dictionary<string, bool>(64);
        private static readonly Dictionary<string, int> IntCache = new Dictionary<string, int>(64);

        private static string lastFloatName;
        private static float lastFloat;
        private static string lastBoolName;
        private static bool lastBool;
        private static string lastIntName;
        private static int lastInt;

        private static bool EnsureSource()
        {
            Dictionary<string, object> current = WorldGeneration.runSettings;
            if (current == null) return false;

            if (!ReferenceEquals(current, source))
            {
                source = current;
                FloatCache.Clear();
                BoolCache.Clear();
                IntCache.Clear();
                lastFloatName = null;
                lastBoolName = null;
                lastIntName = null;
            }
            return true;
        }

        internal static bool TryGetFloat(string name, out float value)
        {
            value = 0f;
            if (name == null || !EnsureSource()) return false;

            if (ReferenceEquals(lastFloatName, name) || string.Equals(lastFloatName, name, StringComparison.Ordinal))
            {
                value = lastFloat;
                return true;
            }

            if (!FloatCache.TryGetValue(name, out value))
            {
                value = (float)source[name];
                FloatCache[name] = value;
            }

            lastFloatName = name;
            lastFloat = value;
            return true;
        }

        internal static bool TryGetBool(string name, out bool value)
        {
            value = false;
            if (name == null || !EnsureSource()) return false;

            if (ReferenceEquals(lastBoolName, name) || string.Equals(lastBoolName, name, StringComparison.Ordinal))
            {
                value = lastBool;
                return true;
            }

            if (!BoolCache.TryGetValue(name, out value))
            {
                value = (bool)source[name];
                BoolCache[name] = value;
            }

            lastBoolName = name;
            lastBool = value;
            return true;
        }

        internal static bool TryGetInt(string name, out int value)
        {
            value = 0;
            if (name == null || !EnsureSource()) return false;

            if (ReferenceEquals(lastIntName, name) || string.Equals(lastIntName, name, StringComparison.Ordinal))
            {
                value = lastInt;
                return true;
            }

            if (!IntCache.TryGetValue(name, out value))
            {
                value = (int)source[name];
                IntCache[name] = value;
            }

            lastIntName = name;
            lastInt = value;
            return true;
        }
    }
}
