using Il2Cpp;
using Il2CppPrime31.ZestKit;
using System;
using UnityEngine;

namespace OG_Addon
{
    public static class UI
    {
        public static void ShowAchieventmentUnlockedNotification(bool instant, string subtitle)
        {
            if (ControllerHelper.gameplayUI is null)
                return;

            var nController = ControllerHelper.gameplayUI.GetAchievementNotification();

            // icons
            nController.slot.gameObject.SetActive(false);
            nController.xpText.gameObject.SetActive(false);
            nController.icon.gameObject.SetActive(true);
            // labels
            nController.label.gameObject.SetActive(true);
            nController.label2.gameObject.SetActive(false);
            nController.label.text = "Challenge Completed!\n<size=26>" + subtitle;
            nController.label2.text = string.Empty;
            // sprites
            nController.targetBlockType = World.BlockType.None;
            nController.targetAchievement = PlayerData.Achievement.Secret1;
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
            if (instant)
            {
                nController.ShowComplete();
                return;
            }
            nController.gameObject.SetActive(true);
            //targetAchievement = achievement;
            nController.icon.sprite = ControllerHelper.uiSpriteStorage.GetAchievementIcon(PlayerData.Achievement.Secret1);
            nController.revealTween = ZestKitExtensions.ZKsizeDeltaTo(nController.rect, new Vector2(nController.maxWidth, nController.rect.sizeDelta.y), 0.4f);
            nController.revealTween.setContext(nController).setCompletionHandler((Action<ITween<Vector2>>)delegate (ITween<Vector2> tween)
            {
                tween.Cast<ITweenControl>().context.Cast<AchievementUnlockedNotification>().ShowComplete();
            }).Cast<ITweenable>().start();
            nController.tweenState = MenuTweenState.Tweening;
            ControllerHelper.audioManager.PlaySFX(AudioManager.SoundType.ShopFlipCardLegendary);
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
            DrawScreenRect(new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), color); // rgiht
            DrawScreenRect(new Rect(rect.xMin, rect.yMin, rect.width, thickness), color); // top
            DrawScreenRect(new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), color); // bottom
        }
    }
}
