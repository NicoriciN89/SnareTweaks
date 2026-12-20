using HarmonyLib;
using Il2Cpp;
using Il2CppTLD.Encryption;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using UnityEngine;

namespace SnareTweaks
{
    /// <summary>What the mod remembers about places: where game was caught and where a catch was stolen. Also the trapper's experience. Kept in the save slot.</summary>
    internal static class Places
    {
        internal const float SameGround = 15f; // metres around a catch that the animals avoid
        private const float SameSnare = 1f;
        private const string SaveKey = "SnareTweaks";

        internal sealed class Place
        {
            public string scene;
            public float x, y, z;
            public float hour;   // when wear was last set, or when the catch was stolen
            public float wear;   // 0 to 1
            public bool stolen;  // a snare that was robbed here

            internal float Distance(Vector3 p) => Vector3.Distance(p, new Vector3(x, y, z));
        }

        private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };
        private static List<Place> _all = new();
        private static int _catches; // that the player has come for in this game

        private sealed class SaveData
        {
            public List<Place> places;
            public int catches;
        }

        /// <summary>The trapper's experience: 0 for a novice, 1 for a master.</summary>
        internal static float Skill => Math.Min(1f, _catches / (float)Math.Max(1, Config.Current.masterCatches));

        internal static int AddExperience() => ++_catches;

        private static string Scene => GameManager.m_ActiveScene;

        private static IEnumerable<Place> Here(bool stolen, Vector3 p, float radius) =>
            _all.Where(a => a.stolen == stolen && a.scene == Scene && a.Distance(p) <= radius);

        private static float WearAt(Place place, float hour)
        {
            float perDay = Config.Current.wearPerCatch / 100f / Math.Max(1, Config.Current.recoveryDays);
            return Math.Max(0f, place.wear - Math.Max(0f, hour - place.hour) / 24f * perDay);
        }

        /// <summary>How much of the chance is gone at this point, 0 to 1.</summary>
        internal static float GetWear(Vector3 p, float hour) =>
            Config.Current.wearPerCatch <= 0 ? 0f
                : Here(false, p, SameGround).Select(a => WearAt(a, hour)).DefaultIfEmpty(0f).Max();

        internal static void AddCatch(Vector3 p, float hour)
        {
            if (Config.Current.wearPerCatch <= 0)
                return;
            Place place = Here(false, p, SameGround).OrderBy(a => a.Distance(p)).FirstOrDefault();
            if (place == null)
                _all.Add(place = new Place { scene = Scene, x = p.x, y = p.y, z = p.z, hour = hour });
            // Snares near each other are caught up one after another, so this catch can be older than the last one.
            float at = Math.Max(hour, place.hour);
            place.wear = Math.Min(1f, WearAt(place, at) + Config.Current.wearPerCatch / 100f);
            place.hour = at;
        }

        internal static void AddTheft(Vector3 p, float hour)
        {
            ClearTheft(p);
            _all.Add(new Place { scene = Scene, x = p.x, y = p.y, z = p.z, hour = hour, stolen = true });
        }

        internal static bool WasRobbed(Vector3 p) => Here(true, p, SameSnare).Any();

        internal static void ClearTheft(Vector3 p) => _all.RemoveAll(a => a.stolen && a.scene == Scene && a.Distance(p) <= SameSnare);

        internal static void Clear()
        {
            _all = new();
            _catches = 0;
        }

        /// <summary>Drops what no longer matters, and anything from the future: that belongs to another game.</summary>
        private static void Prune(float now) =>
            _all.RemoveAll(a => a.hour > now + 0.1f || (a.stolen ? now - a.hour > 30f * 24f : WearAt(a, now) <= 0f));

        internal static void Save(SlotData slot)
        {
            try
            {
                Prune(Snares.Now);
                // Not SaveDataToSlot: it makes a string of the JSON, and the game does not read that back.
                var data = EncryptString.CompressStringToBytes(JsonSerializer.Serialize(new SaveData { places = _all, catches = _catches }, Json));
                slot.Lock(); // the save is written to disk on another thread
                try { slot.m_Dict[SaveKey] = data; }
                finally { slot.UnLock(); }
            }
            catch (Exception ex)
            {
                Core.Log.Warning($"Could not save the places: {ex.Message}");
            }
        }

        internal static void Load(string slotName)
        {
            Clear();
            try
            {
                SlotData slot = SaveGameSlots.GetSaveSlotFromName(slotName);
                if (slot == null || !slot.HasData(SaveKey))
                    return;
                var data = JsonSerializer.Deserialize<SaveData>(EncryptString.DecompressBytesToString(slot.m_Dict[SaveKey]), Json);
                _all = data.places ?? new();
                _catches = data.catches;
            }
            catch (Exception ex)
            {
                Core.Log.Warning($"Could not load the places: {ex.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(SaveGameSystem), nameof(SaveGameSystem.SaveGlobalData))]
    internal static class SavePatch
    {
        private static void Postfix(SlotData __0) => Places.Save(__0);
    }

    [HarmonyPatch(typeof(SaveGameSystem), nameof(SaveGameSystem.RestoreGlobalData))]
    internal static class LoadPatch
    {
        private static void Postfix(string __0) => Places.Load(__0);
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LaunchSandbox))]
    internal static class NewGamePatch
    {
        private static void Prefix() => Places.Clear();
    }
}
