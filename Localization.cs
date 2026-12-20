using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace SnareTweaks
{
    // Loads SNT.* texts from the embedded localization.json.
    // UserData/SnareTweaks/localization.json, if present, is used instead.
    internal static class LocalizationManager
    {
        private static Dictionary<string, Dictionary<string, string>> _data;

        private static Dictionary<string, Dictionary<string, string>> Data => _data ??= Load();

        private const string EmbeddedResource = "SnareTweaks.localization.json";

        private static readonly Dictionary<string, string> LanguageAliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Portuguese"] = "Brazilian",
            ["Simplified Chinese"] = "ChineseSimplified",
            ["Traditional Chinese"] = "ChineseTraditional",
        };

        internal static void Reload() => _data = null;

        private static Dictionary<string, Dictionary<string, string>> Load()
        {
            string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
            string userPath = Path.Combine(
                Path.GetDirectoryName(dllDir) ?? dllDir,
                "UserData", "SnareTweaks", "localization.json");

            if (File.Exists(userPath))
            {
                var fromFile = TryLoadJson(File.ReadAllText(userPath, Encoding.UTF8));
                if (fromFile != null)
                {
                    MelonLogger.Msg($"[SnareTweaks] Localization override: {userPath}");
                    return fromFile;
                }
            }

            using var reader = new StreamReader(
                Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedResource), Encoding.UTF8);
            return TryLoadJson(reader.ReadToEnd()) ?? new();
        }

        private static Dictionary<string, Dictionary<string, string>> TryLoadJson(string json)
        {
            try { return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json); }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[SnareTweaks] Localization parse error: {ex.Message}");
                return null;
            }
        }

        internal static string Get(string key)
        {
            string lang = Localization.Language ?? "English";
            // The game names some languages with a region: "French (France)", "Portuguese (Brazil)".
            int region = lang.IndexOf(" (", StringComparison.Ordinal);
            if (region > 0)
                lang = lang.Substring(0, region);
            if (LanguageAliases.TryGetValue(lang, out string alias))
                lang = alias;

            var data = Data;
            if (data.TryGetValue(lang, out var dict) && dict.TryGetValue(key, out string val))
                return val;
            if (data.TryGetValue("English", out var en) && en.TryGetValue(key, out string enVal))
                return enVal;
            return key;
        }
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.Get))]
    internal static class Patch_LocalizationGet
    {
        static void Postfix(string __0, ref string __result)
        {
            if (__0 == null || !__0.StartsWith("SNT.", StringComparison.Ordinal))
                return;
            __result = LocalizationManager.Get(__0);
        }
    }

    [HarmonyPatch(typeof(Localization), nameof(Localization.LoadAndSelectLanguage))]
    internal static class Patch_LocalizationLoadAndSelect
    {
        static void Prefix() => LocalizationManager.Reload();
    }

    [HarmonyPatch]
    internal static class Patch_DescriptionText
    {
        static bool Prepare() => AccessTools.TypeByName("ModSettings.DescriptionHolder") != null;

        static MethodBase TargetMethod() =>
            AccessTools.PropertyGetter(AccessTools.TypeByName("ModSettings.DescriptionHolder"), "Text");

        static void Postfix(ref string __result)
        {
            if (__result == null || !__result.StartsWith("SNT.", StringComparison.Ordinal))
                return;
            __result = LocalizationManager.Get(__result);
        }
    }
}
