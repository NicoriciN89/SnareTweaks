using MelonLoader.Utils;
using System;
using System.IO;
using System.Text.Json;

namespace SnareTweaks
{
    /// <summary>
    /// The settings in effect. Does not depend on ModSettings, which is optional.
    /// Field names are the keys of the player's SnareTweaks.json: renaming one resets that setting.
    /// </summary>
    public sealed class Config
    {
        internal static readonly Config Defaults = new();
        internal static Config Current = new();

        // The vanilla values of the snare.
        public int hoursBetweenChecks = 12;
        public int catchChance = 50;
        public int breakChance = 15;

        public int wildChance = 40;      // % of the chances above, outside rabbit grounds (vanilla: 0)
        public int ptarmiganShare = 30;  // % of the catch outside rabbit grounds
        public int baitBonus = 30;       // % added to the catch chance by bait, 0 turns it off
        public int spacing = 20;         // metres, 0 turns it off
        public int wearPerCatch = 20;    // % of the chance a place loses with each catch, 0 turns it off
        public int recoveryDays = 5;     // days for a place to get over one catch
        public int theftChance = 15;     // % for each full day a catch lies while the player is in another region
        public bool crows = true;        // circle over a catch
        public int masterBonus = 30;     // % more catches and fewer breaks for a master trapper, 0 turns experience off
        public int masterCatches = 40;   // catches it takes to become one
        public bool showInfo = true;

        internal string Describe() =>
            $"Check every {hoursBetweenChecks} h, catch {catchChance}%, break {breakChance}%, away from rabbits {wildChance}%, ptarmigans {ptarmiganShare}%, " +
            $"spacing {spacing} m, wear {wearPerCatch}% for {recoveryDays} d, theft {theftChance}%, " +
            $"bait +{baitBonus}%, crows {crows}, experience +{masterBonus}% after {masterCatches} catches";

        /// <summary>Reads the file that ModSettings would use, or creates it, so it can be edited by hand.</summary>
        internal static void LoadFile()
        {
            string path = Path.Combine(MelonEnvironment.ModsDirectory, "SnareTweaks.json");
            var options = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
            try
            {
                if (File.Exists(path))
                    Current = JsonSerializer.Deserialize<Config>(File.ReadAllText(path), options) ?? new();
                // Also adds the settings that a file from an older version does not have.
                File.WriteAllText(path, JsonSerializer.Serialize(Current, options));
            }
            catch (Exception ex)
            {
                Core.Log.Warning($"Could not read {path}, using the defaults: {ex.Message}");
            }
        }
    }
}
