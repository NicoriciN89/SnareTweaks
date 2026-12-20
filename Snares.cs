using HarmonyLib;
using Il2Cpp;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnareTweaks
{
    /// <summary>The rules of the mod: what a snare can catch where it stands, and the checks themselves.</summary>
    internal static class Snares
    {
        internal enum Outcome { Nothing, Rabbit, Ptarmigan, Broken, Stolen }

        internal struct Odds
        {
            public SpawnRegion Rabbits;  // null outside rabbit grounds, or when all rabbits there are caught
            public int Sharing;          // set snares within the spacing, this one included
            public float Wear;
            public GearItem Bait;        // null without
            public float Visit;          // how likely an animal comes by, 1 is the vanilla rabbit ground
            public float Catch, Break;   // 0 to 1, for one check
        }

        // Comes with the Far Territory expansion. Without it only rabbits are caught.
        internal static string PtarmiganGear = "GEAR_PtarmiganCarcass";
        private static bool _noPtarmigans;

        // A catch the player has come for is told by its last check: an hour that never comes. The game saves it with the snare.
        private const float Counted = 1e7f;
        private const float AtSnare = 3f; // metres

        // The hour of the last check for snares that were just loaded, see DoRollPatch.
        private static readonly Dictionary<int, float> _loaded = new();

        internal static float Now => GameManager.GetTimeOfDayComponent().GetHoursPlayedNotPaused();

        internal static Odds GetOdds(SnareItem snare, float hour)
        {
            Config config = Config.Current;
            Vector3 position = snare.transform.position;
            var odds = new Odds { Sharing = CountSharing(snare, position), Wear = Places.GetWear(position, hour) };
            if (GameManager.GetWeatherComponent().IsIndoorScene())
                return odds;

            SpawnRegion region = GameManager.GetSpawnRegionManager()?.PointInsideSpawnRegion(position, snare.m_RabbitAssetReference);
            if (region != null && region.m_NumTrapped < region.GetMaxSimultaneousSpawnsDay())
                odds.Rabbits = region;

            odds.Visit = (odds.Rabbits != null ? 1f : config.wildChance / 100f) / odds.Sharing * (1f - odds.Wear);
            Feat_ExpertTrapper feat = GameManager.GetFeatExpertTrapper();
            float bonus = feat != null && feat.IsUnlockedAndEnabled() ? 1f + feat.m_ChanceIncreaseToCatchRabbitsPercent / 100f : 1f;
            float skill = config.masterBonus / 100f * Places.Skill;
            odds.Bait = Bait.Find(position);
            if (odds.Bait != null)
                bonus *= 1f + config.baitBonus / 100f;
            odds.Catch = Mathf.Clamp01(config.catchChance / 100f * bonus * (1f + skill) * odds.Visit);
            odds.Break = Mathf.Clamp01(config.breakChance / 100f * (1f - skill) * odds.Visit);
            return odds;
        }

        private static int CountSharing(SnareItem snare, Vector3 position)
        {
            int count = 1;
            if (Config.Current.spacing <= 0)
                return count;
            foreach (SnareItem other in UnityEngine.Object.FindObjectsOfType<SnareItem>())
                if (other.Pointer != snare.Pointer && other.m_State == SnareState.Set && !IsCarried(other)
                    && Vector3.Distance(other.transform.position, position) < Config.Current.spacing)
                    count++;
            return count;
        }

        private static bool IsCarried(SnareItem snare) => snare.m_GearItem != null && snare.m_GearItem.m_InPlayerInventory;

        /// <summary>Takes the place of SnareItem.Update: does the checks that have come due.</summary>
        internal static void Tick(SnareItem snare)
        {
            if (GameManager.m_IsPaused)
                return;
            // Right after loading the other snares and the spawn regions may not be there yet.
            if (Time.timeSinceLevelLoad < 1f || SaveGameSystem.IsRestoreInProgress())
                return;
            if (snare.m_State != SnareState.Set || IsCarried(snare) || GameManager.GetPlayerManagerComponent().IsPlacementPending(snare.gameObject))
            {
                _loaded.Remove(snare.GetInstanceID()); // it starts anew once it is placed
                if (snare.m_State == SnareState.WithRabbit && !IsCarried(snare))
                    TickCatch(snare);
                return;
            }
            bool loaded = _loaded.Remove(snare.GetInstanceID(), out float last);
            if (!loaded)
                last = snare.m_HoursAtLastRoll;
            float now = Now, interval = Math.Max(1, Config.Current.hoursBetweenChecks);
            last = Math.Min(last, now);
            if (now - last < interval)
            {
                snare.m_HoursAtLastRoll = last;
                return;
            }
            // Nothing is caught before the player's eyes.
            if (!loaded && snare.SkipCheckDueToPlayerProximity())
                return;

            var outcome = Outcome.Nothing;
            while (outcome == Outcome.Nothing && now - last >= interval)
            {
                last += interval;
                outcome = Check(snare, last, now);
            }
            snare.m_HoursAtLastRoll = last;
        }

        private static void TickCatch(SnareItem snare)
        {
            Vector3 position = snare.transform.position;
            Crows.Call(position);
            if (snare.m_HoursAtLastRoll >= Counted || Vector3.Distance(GameManager.GetPlayerTransform().position, position) > AtSnare)
                return;
            snare.m_HoursAtLastRoll = Counted;
            int catches = Places.AddExperience(), needed = Config.Current.masterCatches;
            if (Config.Current.masterBonus > 0 && Config.Current.showInfo && catches <= needed)
                HUDMessage.AddMessage(LocalizationManager.Get("SNT.EXPERIENCE").Replace("{0}", catches.ToString()).Replace("{1}", needed.ToString()), false, false);
        }

        /// <summary>One check, at an hour that can be long past when the player comes back to a region.</summary>
        private static Outcome Check(SnareItem snare, float hour, float now)
        {
            Odds odds = GetOdds(snare, hour);
            Vector3 position = snare.transform.position;
            Outcome outcome;
            if (Utils.RollChance(odds.Catch * 100f))
            {
                outcome = odds.Rabbits == null && Utils.RollChance(Config.Current.ptarmiganShare) ? Outcome.Ptarmigan : Outcome.Rabbit;
                Places.AddCatch(position, hour);
                if (IsStolen(now - hour))
                {
                    outcome = Outcome.Stolen;
                    snare.SetState(SnareState.Default);
                    Places.AddTheft(position, now);
                }
                else
                {
                    snare.SetState(SnareState.WithRabbit);
                    if (outcome == Outcome.Ptarmigan && !SpawnPtarmigan(snare))
                        outcome = Outcome.Rabbit;
                    if (outcome == Outcome.Rabbit)
                        snare.SpawnDeadRabbitOnSnare(snare.m_RabbitAssetReference);
                }
                if (odds.Rabbits != null)
                    odds.Rabbits.m_NumTrapped++;
            }
            else if (Utils.RollChance(odds.Break * 100f))
            {
                outcome = Outcome.Broken;
                snare.SetState(SnareState.Broken);
            }
            else
                return Outcome.Nothing;
            if (odds.Bait != null)
                Bait.Eat(odds.Bait);

            Core.Log.Msg(FormattableString.Invariant(
                $"Snare at {position.x:0}, {position.z:0}: {outcome}, {now - hour:0} h ago (catch {odds.Catch:P0}, break {odds.Break:P0}, rabbit ground {odds.Rabbits != null}, snares {odds.Sharing}, wear {odds.Wear:P0}, bait {odds.Bait != null}, skill {Places.Skill:P0})"));
            return outcome;
        }

        private static bool IsStolen(float hoursInSnare)
        {
            for (int days = (int)(hoursInSnare / 24f); days > 0; days--)
                if (Utils.RollChance(Config.Current.theftChance))
                    return true;
            return false;
        }

        private static bool SpawnPtarmigan(SnareItem snare)
        {
            if (_noPtarmigans)
                return false;
            GearItem carcass = GearItem.InstantiateGearItem(PtarmiganGear);
            if (carcass == null)
            {
                _noPtarmigans = true;
                Core.Log.Msg("This game has no ptarmigans (they come with the Far Territory expansion), so the snares catch rabbits only.");
                return false;
            }
            Transform spawn = snare.m_RabbitSpawnPoint.transform;
            carcass.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            return true;
        }

        /// <summary>The game is loading this snare and wants to do the checks it missed. They are done by Tick when everything is loaded.</summary>
        internal static void Postpone(SnareItem snare)
        {
            if (snare.m_State == SnareState.Set && !IsCarried(snare))
                _loaded.TryAdd(snare.GetInstanceID(), snare.m_HoursAtLastRoll);
        }

        private static int _infoSnare;
        private static float _infoTime;
        private static string _info;

        /// <summary>The line under the name of a snare the player looks at. The HUD shows one line there, no more.</summary>
        internal static string GetInfo(SnareItem snare)
        {
            int id = snare.GetInstanceID();
            if (id == _infoSnare && Time.realtimeSinceStartup - _infoTime < 0.5f)
                return _info;
            _infoSnare = id;
            _infoTime = Time.realtimeSinceStartup;
            return _info = MakeInfo(snare);
        }

        private static string MakeInfo(SnareItem snare)
        {
            Vector3 position = snare.transform.position;
            if (snare.m_State == SnareState.Default)
                return Places.WasRobbed(position) ? LocalizationManager.Get("SNT.STOLEN") : "";
            if (snare.m_State != SnareState.Set)
                return "";

            float now = Now;
            Odds odds = GetOdds(snare, now);
            if (odds.Visit <= 0f)
                return LocalizationManager.Get("SNT.GROUND_NONE");
            // There is room for one remark: what costs the most chance and can be helped comes first.
            string remark = LocalizationManager.Get(odds.Sharing > 1 ? "SNT.TOO_CLOSE" : odds.Wear >= 0.1f ? "SNT.WORN"
                : odds.Rabbits != null ? "SNT.GROUND_RABBITS" : "SNT.GROUND_WILD");
            if (odds.Bait != null)
                remark = LocalizationManager.Get("SNT.WITH_BAIT").Replace("{0}", remark);
            float left = Math.Max(0f, snare.m_HoursAtLastRoll + Config.Current.hoursBetweenChecks - now);
            return LocalizationManager.Get("SNT.INFO_LINE")
                .Replace("{0}", remark)
                .Replace("{1}", Mathf.RoundToInt(odds.Catch * 100f).ToString())
                .Replace("{2}", Mathf.CeilToInt(left).ToString());
        }
    }

    [HarmonyPatch(typeof(SnareItem), nameof(SnareItem.Update))]
    internal static class UpdatePatch
    {
        private static bool Prefix(SnareItem __instance)
        {
            // Twice a second or so is plenty, and the snares take turns.
            if (((Time.frameCount + __instance.GetInstanceID()) & 31) == 0)
                Snares.Tick(__instance);
            return false;
        }
    }

    // With Update replaced, only loading a save calls this: once for each check missed while the player was away.
    [HarmonyPatch(typeof(SnareItem), nameof(SnareItem.DoRoll))]
    internal static class DoRollPatch
    {
        private static bool Prefix(SnareItem __instance)
        {
            Snares.Postpone(__instance);
            return false;
        }
    }

    [HarmonyPatch(typeof(GearItem), nameof(GearItem.GetHoverText))]
    internal static class HoverPatch
    {
        private static void Postfix(GearItem __instance, ref string __result)
        {
            if (!Config.Current.showInfo || __instance.m_SnareItem == null)
                return;
            string info = Snares.GetInfo(__instance.m_SnareItem);
            if (info != "")
                __result += "\n" + info;
        }
    }
}
