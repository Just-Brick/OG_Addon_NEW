using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Il2Cpp;
using HarmonyLib;
using Il2CppPrime31.ZestKit;
using UnityEngine;

namespace OG_Addon.UI
{
    internal sealed class Patches
    {
        private static class Harmony_AchievementUnlockedNotification
        {
            [HarmonyPatch(typeof(AchievementUnlockedNotification), "Show", typeof(PlayerData.Achievement), typeof(bool))]
            private static class Patch_Show
            {
                [HarmonyPrefix]
                private static bool Show(PlayerData.Achievement achievement, bool instant)
                {
                    if (instant) return true;
                    if ((int)achievement != 666) return true;
                    if (!UI.waitingChallengeNotification.HasValue) return true;
                    var vt = UI.waitingChallengeNotification.Value;

                    var nController = ControllerHelper.gameplayUI.GetAchievementNotification();
                    nController.gameObject.SetActive(true);
                    switch (vt.rewardType)
                    {
                        case RewardType.Gem:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.RewardIconGem);
                            break;
                        case RewardType.ByteCoin:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.RewardIconByteCoinBig);
                            break;
                        case RewardType.XP:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.XP_Big);
                            break;
                        case RewardType.VIP:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.RewardIconVIP);
                            break;
                        case RewardType.Item:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementSprite(UISpriteStorage.AchievementSprite.RewardIconItem);
                            break;
                        default:
                            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementIcon(PlayerData.Achievement.Secret1);
                            break;
                    }

                    nController.revealTween = ZestKitExtensions.ZKsizeDeltaTo(nController.rect, new Vector2(nController.maxWidth, nController.rect.sizeDelta.y), 0.4f);
                    nController.revealTween.setContext(nController).setCompletionHandler((Action<ITween<Vector2>>)delegate (ITween<Vector2> tween)
                    {
                        tween.Cast<ITweenControl>().context.Cast<AchievementUnlockedNotification>().ShowComplete();
                    }).Cast<ITweenable>().start();
                    nController.tweenState = MenuTweenState.Tweening;

                    AudioManager.SoundType soundType = AudioManager.SoundType.ShopFlipCardRare;
                    if (vt.rarity == ItemRollValuation.UltraRare) soundType = AudioManager.SoundType.ShopFlipCardUltraRare;
                    if (vt.rarity == ItemRollValuation.Legendary) soundType = AudioManager.SoundType.ShopFlipCardLegendary;
                    if (vt.rarity == ItemRollValuation.LegendaryPlus) soundType = AudioManager.SoundType.RoulettePrizeFiveStar;
                    ControllerHelper.audioManager.PlaySFX(soundType);
                    UI.waitingChallengeNotification = null;
                    nController.waitingAchievement = 0;
                    nController.targetBlockType = 0;
                    return false;
                }
            }
        }
    }
}
