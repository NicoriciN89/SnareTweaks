using Il2Cpp;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace SnareTweaks
{
    /// <summary>
    /// Crows over a catch, the same ones that circle over corpses. The game's own Carrion does the rest:
    /// they are not there at night, in snow and strong wind, or right next to another flock.
    /// </summary>
    internal static class Crows
    {
        private const string Flock = "WILDLIFE_CrowFlockForCorpse";
        private const float AtSnare = 2f; // metres

        private static readonly List<Carrion> _flocks = new();
        private static float _nextUpdate;
        private static AsyncOperationHandle<GameObject> _prefab;

        /// <summary>Calls the crows to a snare with a catch, if they are not there yet.</summary>
        internal static void Call(Vector3 position)
        {
            _flocks.RemoveAll(a => a == null); // gone with the region
            if (!Config.Current.crows || _flocks.Exists(a => Vector3.Distance(a.transform.position, position) < AtSnare) || !HasCatch(position))
                return;
            // Never wait for it here: this can run while the game is loading a region. The next call finds it ready.
            _prefab ??= Addressables.LoadAssetAsync<GameObject>(Flock);
            if (!_prefab.IsDone || _prefab.Result == null)
                return;
            var place = new GameObject("SnareTweaksCrows");
            place.transform.position = position;
            var crows = place.AddComponent<Carrion>();
            // The values of the corpses in the game, with fewer birds.
            crows.m_Prefab = _prefab.Result;
            crows.m_MinFlockSize = 2;
            crows.m_MaxFlockSize = 3;
            crows.m_LodDistance = 200f;
            crows.m_FlyDistanceAboveTarget = 30f;
            crows.m_LoopAudio = "PLAY_CROWCAWSDISTANT";
            _flocks.Add(crows);
        }

        /// <summary>Sends the crows away when the catch is gone. The snare itself may be gone by then too.</summary>
        internal static void Update()
        {
            if (_flocks.Count == 0 || Time.time < _nextUpdate)
                return;
            _nextUpdate = Time.time + 3f;
            for (int i = _flocks.Count - 1; i >= 0; i--)
            {
                Carrion crows = _flocks[i];
                if (crows != null)
                {
                    bool stay = Config.Current.crows && HasCatch(crows.transform.position);
                    crows.ForceDisperse(!stay);
                    if (stay || !crows.HasDispersed())
                        continue;
                    crows.Destroy();
                    UnityEngine.Object.Destroy(crows.gameObject);
                }
                _flocks.RemoveAt(i);
            }
        }

        private static bool HasCatch(Vector3 position)
        {
            foreach (BodyHarvest body in BodyHarvestManager.m_BodyHarvestList)
                if (body != null && IsAt(body.transform, position))
                    return true;
            // A bird is an item from the start.
            foreach (GearItem gear in GearManager.m_Gear)
                if (gear != null && !gear.m_InPlayerInventory && IsAt(gear.transform, position) && gear.m_BodyHarvest != null)
                    return true;
            return false;
        }

        private static bool IsAt(Transform body, Vector3 position) =>
            body.gameObject.activeInHierarchy && Vector3.Distance(body.position, position) < AtSnare;
    }
}
