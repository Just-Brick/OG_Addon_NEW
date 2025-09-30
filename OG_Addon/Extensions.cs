using Il2Cpp;
using Il2CppBasicTypes;
using UnityEngine;
using System.Collections.Generic;

namespace OG_Addon.Extensions
{
    static class Extensions
    {
        public static int ToInt(this PlayerData.InventoryKey inventoryKey)
        {
            return PlayerData.InventoryKey.InventoryKeyToInt(inventoryKey);
        }

        public static Vector2 ToWorldPoint(this Vector2i mapPoint)
        {
            return new Vector2(mapPoint.x * ConfigData.tileSizeX, mapPoint.y * ConfigData.tileSizeY);
        }

        public static Vector2i ToMapPoint(this Vector2 worldPoint)
        {
            return PositionConversions.ConvertWorldPointToMapPoint(worldPoint.x, worldPoint.y);
        }

        public static Vector2i ToMapPoint(this Vector3 worldPoint)
        {
            return PositionConversions.ConvertWorldPointToMapPoint(worldPoint.x, worldPoint.y);
        }

        public static bool AddIfNotContain<T>(this List<T> list, T item)
        {
            if (list != null && item != null && !list.Contains(item))
            {
                list.Add(item);
                return true;
            }
            else
            {
                return false;
            }
        }

        public static string Localize(this string localizationKey)
        {
            return TextManager.GetLocalizedText(localizationKey);
        }
    }
}
