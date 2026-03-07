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
    public class SellOMatDataExtensions
    {
        private static readonly Dictionary<IntPtr, ExtraData> _extraData = new Dictionary<IntPtr, ExtraData>();
        private static readonly object _lock = new object();

        private class ExtraData
        {
            public int Price;
            public int Amount;
            public PlayerData.InventoryKey Item;

            public ExtraData()
            {
                Price = 0;
                Amount = 0;
                Item = default;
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

        public static int GetPrice(SellOMatData sellOMat)
        {
            if (sellOMat == null || sellOMat.Pointer == IntPtr.Zero) return 0;

            lock (_lock)
            {
                IntPtr ptr = sellOMat.Pointer;
                if (_extraData.TryGetValue(ptr, out var data))
                {
                    return data.Price;
                }
                return 0;
            }
        }

        public static void SetPrice(SellOMatData sellOMat, int price)
        {
            if (sellOMat == null || sellOMat.Pointer == IntPtr.Zero) return;

            lock (_lock)
            {
                IntPtr ptr = sellOMat.Pointer;
                if (!_extraData.TryGetValue(ptr, out var data))
                {
                    data = new ExtraData();
                    _extraData[ptr] = data;
                }
                data.Price = price;
            }
        }

        public static int GetAmount(SellOMatData sellOMat)
        {
            if (sellOMat == null || sellOMat.Pointer == IntPtr.Zero) return 0;

            lock (_lock)
            {
                IntPtr ptr = sellOMat.Pointer;
                if (_extraData.TryGetValue(ptr, out var data))
                {
                    return data.Amount;
                }
                return 0;
            }
        }

        public static void SetAmount(SellOMatData sellOMat, int amount)
        {
            if (sellOMat == null || sellOMat.Pointer == IntPtr.Zero) return;

            lock (_lock)
            {
                IntPtr ptr = sellOMat.Pointer;
                if (!_extraData.TryGetValue(ptr, out var data))
                {
                    data = new ExtraData();
                    _extraData[ptr] = data;
                }
                data.Amount = amount;
            }
        }

        public static PlayerData.InventoryKey GetItem(SellOMatData sellOMat)
        {
            if (sellOMat == null || sellOMat.Pointer == IntPtr.Zero) return default;

            lock (_lock)
            {
                IntPtr ptr = sellOMat.Pointer;
                if (_extraData.TryGetValue(ptr, out var data))
                {
                    return data.Item;
                }
                return default;
            }
        }

        public static void SetItem(SellOMatData sellOMat, PlayerData.InventoryKey item)
        {
            if (sellOMat == null || sellOMat.Pointer == IntPtr.Zero) return;

            lock (_lock)
            {
                IntPtr ptr = sellOMat.Pointer;
                if (!_extraData.TryGetValue(ptr, out var data))
                {
                    data = new ExtraData();
                    _extraData[ptr] = data;
                }
                data.Item = item;
            }
        }

        public static void RemoveData(SellOMatData sellOMat)
        {
            if (sellOMat == null || sellOMat.Pointer == IntPtr.Zero) return;

            lock (_lock)
            {
                IntPtr ptr = sellOMat.Pointer;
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
                MelonLogger.Msg($"=== Dumping all SellOMatData ({_extraData.Count} entries) ===");
                foreach (var kvp in _extraData)
                {
                    MelonLogger.Msg($"Ptr: {kvp.Key}, Price: {kvp.Value.Price}, Amount: {kvp.Value.Amount}, Item: {kvp.Value.Item}");
                }
            }
        }
    }

    [HarmonyPatch(typeof(SellOMatData))]
    public static class SellOMatDataPatches
    {
        [HarmonyPatch(nameof(SellOMatData.GetAsBSON))]
        [HarmonyPostfix]
        public static void GetAsBSONPostfix(SellOMatData __instance, ref BSONObject __result)
        {
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero) return;

                IntPtr ptr = __instance.Pointer;
                int price = SellOMatDataExtensions.GetPrice(__instance);
                int amount = SellOMatDataExtensions.GetAmount(__instance);
                var item = SellOMatDataExtensions.GetItem(__instance);

                __result[NetStrings.ByteCoinAmount] = price;
                __result[NetStrings.Amount] = amount;
                __result[NetStrings.InventoryKey] = item.ToInt();
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error in GetAsBSONPostfix: {e}");
            }
        }

        [HarmonyPatch(nameof(SellOMatData.SetViaBSON))]
        [HarmonyPrefix]
        public static void SetViaBSONPrefix(SellOMatData __instance, BSONObject bson)
        {
            try
            {
                if (__instance == null || __instance.Pointer == IntPtr.Zero || bson == null) return;

                IntPtr ptr = __instance.Pointer;

                if (bson.ContainsKey(NetStrings.ByteCoinAmount))
                {
                    int price = bson[NetStrings.ByteCoinAmount].int32Value;
                    SellOMatDataExtensions.SetPrice(__instance, price);
                }

                if (bson.ContainsKey(NetStrings.Amount))
                {
                    int amount = bson[NetStrings.Amount].int32Value;
                    SellOMatDataExtensions.SetAmount(__instance, amount);
                }

                if (bson.ContainsKey(NetStrings.InventoryKey))
                {
                    int itemValue = bson[NetStrings.InventoryKey].int32Value;
                    var item = PlayerData.InventoryKey.IntToInventoryKey(itemValue);
                    SellOMatDataExtensions.SetItem(__instance, item);
                }
            }
            catch (Exception e)
            {
                MelonLogger.Error($"Error in SetViaBSONPrefix: {e}");
            }
        }
    }
}
