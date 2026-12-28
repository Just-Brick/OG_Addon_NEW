using Il2Cpp;
using Il2CppBasicTypes;
using Il2CppPrime31.ZestKit;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OG_Addon.UI
{
    public static class UI
    {
        internal static (string title, string subtitle, ItemRollValuation rarity, RewardType rewardType)? waitingChallengeNotification;

        public static void ShowChallengeCompleteNotification(bool instant, string title, string subtitle, ItemRollValuation rarity, RewardType rewardType)
        {
            if (ControllerHelper.gameplayUI is null)
                return;

            var nController = ControllerHelper.gameplayUI.GetAchievementNotification();
            string colorTag = "<#5DF060>";
            switch (rarity)
            {
                case ItemRollValuation.Common:
                    colorTag = TextManager.commonRarityColorTag;
                    break;
                case ItemRollValuation.Uncommon:
                    colorTag = TextManager.uncommonRarityColorTag;
                    break;
                case ItemRollValuation.Rare:
                    colorTag = TextManager.rareRarityColorTag;
                    break;
                case ItemRollValuation.UltraRare:
                    colorTag = TextManager.ultraRareRarityColorTag;
                    break;
                case ItemRollValuation.Legendary:
                    colorTag = TextManager.legendaryRarityColorTag;
                    break;
                case ItemRollValuation.LegendaryPlus:
                    colorTag = TextManager.legendaryRarityPlusColorTag;
                    break;
            }

            // icons
            nController.slot.gameObject.SetActive(false);
            nController.xpText.gameObject.SetActive(false);
            nController.icon.gameObject.SetActive(true);
            // labels
            nController.label.gameObject.SetActive(true);
            nController.label2.gameObject.SetActive(false);
            nController.label.text = $"<align=left><line-indent=2%>{colorTag}{title}\n</color><size=34><#FFFFFF>{subtitle}</color>";
            nController.label2.text = string.Empty;
            // sprites
            nController.targetBlockType = World.BlockType.None;
            nController.targetAchievement = 0;
            if (nController.tweenState == MenuTweenState.Visible)
            {
                return;
            }
            if (nController.revealTween != null)
            {
                if (nController.revealTween.Cast<ITweenable>().isRunning())
                {
                    nController.revealTween.Cast<ITweenable>().stop(true, false);
                }
                nController.revealTween = null;
            }
            nController.gameObject.SetActive(true);
            if (instant)
            {
                nController.ShowComplete();
                waitingChallengeNotification = null;
                return;
            }
            else
            {
                //nController.targetAchievement = (PlayerData.Achievement)666;
                waitingChallengeNotification = (title, subtitle, rarity, rewardType);
                nController.ShowWhenPossible((PlayerData.Achievement)666);
                return;
            }
            
        }

        public static void DrawScreenRect(Rect rect, Color color)
        {
            Color oldColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = oldColor;
        }

        public static void DrawScreenRectBorder(Rect rect, float thickness, Color color)
        {
            DrawScreenRect(new Rect(rect.xMin, rect.yMin, thickness, rect.height), color); // left
            DrawScreenRect(new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), color); // right
            DrawScreenRect(new Rect(rect.xMin, rect.yMin, rect.width, thickness), color); // top
            DrawScreenRect(new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), color); // bottom
        }

        public static void DoCustomNotification(string text, Vector2i mapPoint)
        {
            if (mapPoint.y >= ControllerHelper.worldController.world.worldSizeY)
            {
                mapPoint.y = ControllerHelper.worldController.world.worldSizeY - 1;
            }
            var nController = ControllerHelper.notificationController;
            if (nController is null) return;
            if (nController.notifications[nController.notificationsIndex] == null)
            {
                nController.notifications[nController.notificationsIndex] = UnityEngine.Object.Instantiate<GameObject>(nController.notificationPrefab, ControllerHelper.worldController.ConvertMapPointToWorldPoint(mapPoint), nController.notificationPrefab.transform.rotation);
                nController.notificationTextMeshPros[nController.notificationsIndex] = nController.notifications[nController.notificationsIndex].GetComponent<Il2CppTMPro.TextMeshPro>();
                nController.notificationDestroyTextAnimation[nController.notificationsIndex] = nController.notifications[nController.notificationsIndex].GetComponent<DestroyTextAnimation>();
            }
            nController.notifications[nController.notificationsIndex].transform.position = ControllerHelper.worldController.ConvertMapPointToWorldPoint(mapPoint);
            nController.notificationTextMeshPros[nController.notificationsIndex].text = text;
            nController.notificationDestroyTextAnimation[nController.notificationsIndex].StartAnimation();
            nController.notifications[nController.notificationsIndex].SetActive(true);
            nController.notificationsIndex++;
            if (nController.notificationsIndex >= nController.notifications.Length)
            {
                nController.notificationsIndex = 0;
            }
        }

        public static void DoPopupNotification(string title, string description)
        {
            if (ControllerHelper.rootUI != null)
            {
                InfoPopupUI.SetupInfoPopup(title, description);
                //ControllerHelper.rootUI.OnOrOffMenu(Il2CppInterop.Runtime.Il2CppType.Of<InfoPopupUI>());
                InfoPopupUI.ForceShowMenu();
            }
        }
    }
}
