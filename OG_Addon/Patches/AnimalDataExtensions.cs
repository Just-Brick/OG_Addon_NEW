using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppKernys.Bson;
using MelonLoader;
using OG_Addon.Extensions;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace OG_Addon
{
    public class AnimalDataExtensions
    {
        private static readonly Dictionary<IntPtr, ExtraData> _extraData = new Dictionary<IntPtr, ExtraData>();
        private static readonly object _lock = new object();

        private class ExtraData
        {
            public long AvailabilityTicks;

            public ExtraData()
            {
                const long UnixEpochTicks = 621355968000000000;
                AvailabilityTicks = UnixEpochTicks;
            }
        }

        public static void CleanupStaleData()
        {
            lock (_lock)
            {
                var toRemove = new List<IntPtr>();

                foreach (var kvp in _extraData)
                {
                    try
                    {
                        var obj = new Il2CppObjectBase(kvp.Key);
                        if (obj.Pointer == IntPtr.Zero)
                        {
                            toRemove.Add(kvp.Key);
                        }
                    }
                    catch
                    {
                        toRemove.Add(kvp.Key);
                    }
                }

                foreach (var ptr in toRemove)
                {
                    _extraData.Remove(ptr);
                    //MelonLogger.Msg($"Cleaned up stale data for ptr {ptr}");
                }
            }
        }

        public static long GetAvailabilityTicks(WorldItemBase animal)
        {
            if (animal == null || animal.Pointer == IntPtr.Zero) return 0;

            lock (_lock)
            {
                IntPtr ptr = animal.Pointer;
                if (_extraData.TryGetValue(ptr, out var data))
                {
                    return data.AvailabilityTicks;
                }
                return 0;
            }
        }

        public static void SetAvailabilityTicks(WorldItemBase animal, long ticks)
        {
            if (animal == null || animal.Pointer == IntPtr.Zero) return;

            lock (_lock)
            {
                IntPtr ptr = animal.Pointer;
                if (!_extraData.TryGetValue(ptr, out var data))
                {
                    data = new ExtraData();
                    _extraData[ptr] = data;
                }
                data.AvailabilityTicks = ticks;
            }
        }
        
        public static void RemoveData(WorldItemBase animal)
        {
            if (animal == null || animal.Pointer == IntPtr.Zero) return;

            lock (_lock)
            {
                IntPtr ptr = animal.Pointer;
                if (_extraData.ContainsKey(ptr))
                {
                    _extraData.Remove(ptr);
                }
            }
        }

        public static void DumpAllData()
        {
            lock (_lock)
            {
                MelonLogger.Msg($"=== Dumping all AnimalData ({_extraData.Count} entries) ===");
                foreach (var kvp in _extraData)
                {
                    MelonLogger.Msg($"Ptr: {kvp.Key}, AvailabilityTicks: {kvp.Value.AvailabilityTicks}");
                }
            }
        }
    }

    [HarmonyPatch(typeof(CowData))]
    public static class CowDataPatches
    {
        private static readonly string availabilityKey = "availableTicks";

        [HarmonyPatch(nameof(CowData.GetAsBSON))]
        [HarmonyPostfix]
        public static void GetAsBSONPostfix(CowData __instance, ref BSONObject __result)
        {
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero) return;

                IntPtr ptr = __instance.Pointer;
                long availabilityTicks = AnimalDataExtensions.GetAvailabilityTicks(__instance);

                __result[availabilityKey] = availabilityTicks;
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error in GetAsBSONPostfix: {e}");
            }
        }

        [HarmonyPatch(nameof(CowData.SetViaBSON))]
        [HarmonyPrefix]
        public static void SetViaBSONPrefix(CowData __instance, BSONObject bson)
        {
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero || bson == null) return;

                IntPtr ptr = __instance.Pointer;

                if (bson.ContainsKey(availabilityKey))
                {
                    long ticks = bson[availabilityKey].int64Value;
                    AnimalDataExtensions.SetAvailabilityTicks(__instance, ticks);
                }
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error in SetViaBSONPrefix: {e}");
            }
        }
    }


    [HarmonyPatch(typeof(SheepData))]
    public static class SheepDataPatches
    {
        private static readonly string availabilityKey = "availableTicks";

        [HarmonyPatch(nameof(SheepData.GetAsBSON))]
        [HarmonyPostfix]
        public static void GetAsBSONPostfix(SheepData __instance, ref BSONObject __result)
        {
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero) return;

                IntPtr ptr = __instance.Pointer;
                long availabilityTicks = AnimalDataExtensions.GetAvailabilityTicks(__instance);

                __result[availabilityKey] = availabilityTicks;
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error in GetAsBSONPostfix: {e}");
            }
        }

        [HarmonyPatch(nameof(SheepData.SetViaBSON))]
        [HarmonyPrefix]
        public static void SetViaBSONPrefix(SheepData __instance, BSONObject bson)
        {
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero || bson == null) return;

                IntPtr ptr = __instance.Pointer;

                if (bson.ContainsKey(availabilityKey))
                {
                    long ticks = bson[availabilityKey].int64Value;
                    AnimalDataExtensions.SetAvailabilityTicks(__instance, ticks);
                }
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error in SetViaBSONPrefix: {e}");
            }
        }
    }


    [HarmonyPatch(typeof(ChickenData))]
    public static class ChickenDataPatches
    {
        private static readonly string availabilityKey = "availableTicks";

        [HarmonyPatch(nameof(ChickenData.GetAsBSON))]
        [HarmonyPostfix]
        public static void GetAsBSONPostfix(ChickenData __instance, ref BSONObject __result)
        {
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero) return;

                IntPtr ptr = __instance.Pointer;
                long availabilityTicks = AnimalDataExtensions.GetAvailabilityTicks(__instance);

                __result[availabilityKey] = availabilityTicks;
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error in GetAsBSONPostfix: {e}");
            }
        }

        [HarmonyPatch(nameof(ChickenData.SetViaBSON))]
        [HarmonyPrefix]
        public static void SetViaBSONPrefix(SheepData __instance, BSONObject bson)
        {
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero || bson == null) return;

                IntPtr ptr = __instance.Pointer;

                if (bson.ContainsKey(availabilityKey))
                {
                    long ticks = bson[availabilityKey].int64Value;
                    AnimalDataExtensions.SetAvailabilityTicks(__instance, ticks);
                }
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error in SetViaBSONPrefix: {e}");
            }
        }
    }
}
