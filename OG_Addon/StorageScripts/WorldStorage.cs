using Il2Cpp;
using Il2CppBasicTypes;
using Il2CppInterop;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
//using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace OG_Addon.StorageScripts
{
    public class WorldStorage
    {
        public WorldStorage(WorldController worldController)
        {
            this.worldController = worldController;
        }

        private WorldController worldController;
        private World world => worldController.world;

        private Dictionary<GameObject, SpriteRenderer[]> sellOMatSpriteRenderers;

        public void UpdateSellOMatVisual(Vector2i mapPoint, PlayerData.InventoryKey itemKey)
        {
            var blockArray = worldController.blockGameObjects.Cast<Il2CppSystem.Array>();
            if (blockArray == null) return;

            var blockObjRaw = blockArray.GetValue(mapPoint.x, mapPoint.y);
            if (blockObjRaw == null) return;
            GameObject blockBase = blockObjRaw.Cast<GameObject>();

            Transform existing = blockBase.transform.Find(ConfigData.displayBlockName);
            GameObject visualObj;

            if (existing != null)
            {
                visualObj = existing.gameObject;
            }
            else
            {
                GameObject prefabToUse = (itemKey.itemType == PlayerData.InventoryItemType.Seed)
                    ? worldController.displaySeedPrefab
                    : worldController.displayBlockPrefab;

                if (prefabToUse == null) return;

                visualObj = Object.Instantiate<GameObject>(prefabToUse, blockBase.transform);
                visualObj.name = ConfigData.displayBlockName;
            }

            // 3. Работа со словарем и SpriteRenderer
            sellOMatSpriteRenderers ??= new Dictionary<GameObject, SpriteRenderer[]>();
            if (!sellOMatSpriteRenderers.ContainsKey(visualObj))
            {
                SpriteRenderer sr = visualObj.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingLayerName = "TreeBlockImage";
                    sellOMatSpriteRenderers[visualObj] = new SpriteRenderer[] { sr };
                }
            }

            if (!sellOMatSpriteRenderers.ContainsKey(visualObj)) return;
            SpriteRenderer renderer = sellOMatSpriteRenderers[visualObj][0];

            if (itemKey.itemType == PlayerData.InventoryItemType.Seed)
            {
                renderer.sprite = ControllerHelper.genericStorage.GetSeedSprite(itemKey.blockType, false);
                int h = 0, s = 0, l = 0;
                 ConfigData.GetSeedHSLViaRef(itemKey.blockType, h, s, l);
         renderer.color = Functions.HSLToColor(h, s, l);
    }
            else
            {
                renderer.sprite = ControllerHelper.genericStorage.GetSpriteForUI(itemKey);
                renderer.color = Color.white;
            }

            if (renderer.sprite != null)
            {
                if (itemKey.itemType == PlayerData.InventoryItemType.Seed)
                {
                    float fixedScale = 0.35f;
                    renderer.transform.localScale = Vector3.one * fixedScale;

                    Rect rect = renderer.sprite.rect;
                    float num = 16f - rect.width / 2f;
                    float num2 = 16f - rect.height / 2f;

                    renderer.transform.localPosition = new Vector3(
                        num * 0.01f * fixedScale + 0.06f - 0.025f,
                        num2 * 0.01f * fixedScale + 0.06f + 0.095f,
                        0f
                    );
                }
                else
                {
                    float fixedScale = 0.23f;
                    renderer.transform.localScale = Vector3.one * fixedScale;

                    Rect rect = renderer.sprite.rect;
                    float num = 16f - rect.width / 2f;
                    float num2 = 16f - rect.height / 2f;

                    renderer.transform.localPosition = new Vector3(
                        num * 0.01f * fixedScale + 0.06f - 0.008f,
                        num2 * 0.01f * fixedScale + 0.06f + 0.115f,
                        0f
                    );
                }
            }
        }

        public void ClearSellOMatVisual(Vector2i mapPoint)
        {
            var blockArray = worldController.blockGameObjects.Cast<Il2CppSystem.Array>();
            if (blockArray == null) return;

            var blockObjRaw = blockArray.GetValue(mapPoint.x, mapPoint.y);
            if (blockObjRaw == null) return;

            GameObject blockBase = blockObjRaw.Cast<GameObject>();

            Transform displayTransform = blockBase.transform.Find(ConfigData.displayBlockName);

            if (displayTransform != null)
            {
                GameObject displayObj = displayTransform.gameObject;

                if (sellOMatSpriteRenderers.ContainsKey(displayObj))
                {
                    sellOMatSpriteRenderers.Remove(displayObj);
                }

                Object.DestroyImmediate(displayObj);
            }
        }
    }
}
