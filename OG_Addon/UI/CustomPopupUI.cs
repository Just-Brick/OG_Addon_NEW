using Il2Cpp;
using Il2CppPrime31.ZestKit;
using Il2CppSystem.Collections;
//using System.Collections.Generic;
//using System.Collections;
using Il2CppSystem.Collections.Generic;
using Il2CppTMPro;
using MelonLoader;
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using static Il2CppInterop.Runtime.Il2CppType;

namespace OG_Addon.UI
{
    public class CustomPopupUI : BaseMenuUI
    {
        public Sprite disabledButtonSprite;

        private static PopupMode popupMode = PopupMode.OkAndCancel;

        private static PopupEvent positiveButtonAction = null;

        private static PopupEvent negativeButtonAction = null;

        private ITween<Vector3> popupTween;

        private static readonly Vector3 hiddenScale = BaseMenuUI.globalHiddenScaleVector3;

        private static Vector3 visibleScale = Vector3.one;

        private static float scaleFactor = 1f;

        private static float okTimer = 0f;

        private static string positiveButtonText;

        private static string negativeButtonText;

        private static string headerTextString;

        private static string bodyTextString;

        private static bool useRibbon = false;

        private Button positiveButton;

        private Button negativeButton;

        private Button actionButton;

        private TextMeshProUGUI positiveText;

        private TextMeshProUGUI negativeText;

        private TextMeshProUGUI actionText;

        private Image headerBGdefault;

        private TextMeshProUGUI headerText;

        private Image headerBGRibbon;

        private TextMeshProUGUI ribbonHeaderText;

        private TextMeshProUGUI bodyText;

        private static int blackVeilLayer = 0;

        public override void FindOwnComponents()
        {
            headerBGdefault = FindComponent<Image>("HeaderBG");
            headerText = FindComponent<TextMeshProUGUI>("HeaderText");
            headerBGRibbon = FindComponent<Image>("RibbonHeaderBG");
            ribbonHeaderText = FindComponent<TextMeshProUGUI>("RibbonHeaderText");
            bodyText = FindComponent<TextMeshProUGUI>("BodyText");
            positiveButton = FindComponent<Button>("PositiveButton");
            negativeButton = FindComponent<Button>("NegativeButton");
            actionButton = FindComponent<Button>("ActionButton");
            positiveText = FindComponent<TextMeshProUGUI>("PositiveText");
            negativeText = FindComponent<TextMeshProUGUI>("NegativeText");
            actionText = FindComponent<TextMeshProUGUI>("ActionButtonText");
        }

        public void SetupForMainMenu()
        {
            visibleScale = Vector3.one;
            transform.localScale = hiddenScale;
            transform.localPosition = Vector3.zero;
            gameObject.SetActive(false);
        }

        public override void SetupMenu(int width, int height)
        {
            scaleFactor = BaseMenuUI.globalScaleFactor;
            visibleScale = new Vector3(scaleFactor, scaleFactor, 1f);
        }

        private void Update()
        {
            if (tweenState != MenuTweenState.Visible)
            {
                return;
            }
            CheckForMisclick();
            if (!(okTimer > 0f))
            {
                return;
            }
            if (positiveButton.enabled)
            {
                positiveButton.enabled = false;
                ToggleButtonSprite(positiveButton.image);
            }
            positiveText.text = Mathf.CeilToInt(okTimer).ToString();
            okTimer -= Time.deltaTime;
            if (okTimer <= 0f)
            {
                if (!positiveButton.enabled)
                {
                    positiveButton.enabled = true;
                    ToggleButtonSprite(positiveButton.image);
                }
                okTimer = 0f;
                positiveText.text = positiveButtonText;
            }
        }

        private void ToggleButtonSprite(Image currentImage)
        {
            Sprite sprite = disabledButtonSprite;
            disabledButtonSprite = currentImage.sprite;
            currentImage.sprite = sprite;
        }

        public override void DoVisualRefresh()
        {
            //IL_0006: Unknown result type (might be due to invalid IL or missing references)
            transform.localScale = hiddenScale;
            headerBGdefault.gameObject.SetActive(!useRibbon);
            gameObject.SetActive(!useRibbon);
            headerBGRibbon.gameObject.SetActive(useRibbon);
            ribbonHeaderText.gameObject.SetActive(useRibbon);
            if (popupMode == PopupMode.JustAction)
            {
                BaseMenuUI.DisableButtons(new Button[2] { negativeButton, positiveButton });
                BaseMenuUI.DisableTexts(new TextMeshProUGUI[2] { negativeText, positiveText });
                BaseMenuUI.EnableButton(actionButton);
                BaseMenuUI.EnableText(actionText);
                actionText.text = positiveButtonText;
            }
            else if (popupMode == PopupMode.OkAndCancel)
            {
                BaseMenuUI.DisableButton(actionButton);
                BaseMenuUI.DisableText(actionText);
                BaseMenuUI.EnableButtons(new Button[2] { negativeButton, positiveButton });
                BaseMenuUI.EnableTexts(new TextMeshProUGUI[2] { negativeText, positiveText });
                positiveText.text = positiveButtonText;
                negativeText.text = negativeButtonText;
            }
            else if (popupMode == PopupMode.ActionAndClose)
            {
                BaseMenuUI.DisableButtons(new Button[2] { negativeButton, positiveButton });
                BaseMenuUI.DisableTexts(new TextMeshProUGUI[2] { negativeText, positiveText });
                BaseMenuUI.EnableButton(actionButton);
                BaseMenuUI.EnableText(actionText);
                actionText.text = positiveButtonText;
            }
            else if (popupMode == PopupMode.OkAndCancelAndClose)
            {
                BaseMenuUI.DisableButton(actionButton);
                BaseMenuUI.DisableText(actionText);
                BaseMenuUI.EnableButtons(new Button[2] { negativeButton, positiveButton });
                BaseMenuUI.EnableTexts(new TextMeshProUGUI[2] { negativeText, positiveText });
                positiveText.text = positiveButtonText;
                negativeText.text = negativeButtonText;
            }
            bodyText.text = bodyTextString;
            TextMeshProUGUI obj = headerText;
            string text = headerTextString;
            ribbonHeaderText.text = text;
            obj.text = text;
        }

        public override void SetPlayerMenuStatusIcon(bool iconOn)
        {
            base.SetPlayerMenuStatusIcon(iconOn);
        }

        public override bool DoesMenuNeedBlackVeil()
        {
            return true;
        }

        public override int GetBlackVeilLayer()
        {
            return blackVeilLayer;
        }

        //public override IEnumerator DoHideAnimation(bool doInstant = false)
        //{
        //    yield return new WaitForEndOfFrame();
        //    PopupAnimation(doAfterTween: delegate (ITween<Vector3> tween)
        //    {
        //        CustomPopupUI bluePopupUI = tween.Cast<ITweenControl>().context.Cast<CustomPopupUI>();
        //        bluePopupUI.HideCompleted();
        //    }, newLocalScale: hiddenScale, newState: MenuTweenState.Hidden, forced: false);
        //}

        //public override IEnumerator DoShowAnimation(bool doInstant = false)
        //{
        //    yield return new WaitForEndOfFrame();

        //    //yield return new WaitForEndOfFrame();
        //    PopupAnimation(doAfterTween: delegate (ITween<Vector3> tween)
        //    {
        //        CustomPopupUI bluePopupUI = tween.Cast<ITweenControl>().context.Cast<CustomPopupUI>();
        //        bluePopupUI.ShowCompleted();
        //    }, newLocalScale: visibleScale, newState: MenuTweenState.Visible, forced: false);
        //}

        private void PopupAnimation(Vector3 newLocalScale, MenuTweenState newState, bool forced, Action<ITween<Vector3>> doAfterTween)
        {
            if (forced)
            {
                tweenState = newState;
                if (popupTween != null)
                {
                    popupTween.Cast<ITweenable>().stop(true, false);
                }
                transform.localScale = newLocalScale;
            }
            else
            {
                tweenState = MenuTweenState.Tweening;
                popupTween = ZestKitExtensions.ZKlocalScaleTo(transform, newLocalScale, 0.15f).setContext(this).setCompletionHandler(doAfterTween);
                popupTween.Cast<ITweenable>().start();
            }
        }

        private void HideCompleted()
        {
            tweenState = MenuTweenState.Hidden;
            gameObject.SetActive(false);
        }

        private void ShowCompleted()
        {
            tweenState = MenuTweenState.Visible;
        }

        public void ForceHideMenu()
        {
            if (popupTween != null && popupTween.Cast<ITweenable>().isRunning())
            {
                popupTween.Cast<ITweenable>().stop(true, true);
            }
            HideCompleted();
        }

        public static void SetPopupValue(PopupMode mode, string topicText = "placeholder", string bodyText = "more placeholder", string positiveOrActionButtonText = "Ok", string negativeButtonText = "Cancel", PopupEvent positiveAction = null, PopupEvent negativeAction = null, float okTimer = 0f, int blackVeilLayer = 0, bool useRibbon = false)
        {
            popupMode = mode;
            if (mode == PopupMode.JustClose)
            {
                popupMode = PopupMode.JustAction;
            }
            headerTextString = topicText;
            bodyTextString = bodyText;
            positiveButtonAction = positiveAction;
            negativeButtonAction = negativeAction;
            positiveButtonText = positiveOrActionButtonText;
            CustomPopupUI.negativeButtonText = negativeButtonText;
            if (okTimer > 0f)
            {
                CustomPopupUI.okTimer = okTimer;
            }
            CustomPopupUI.blackVeilLayer = blackVeilLayer;
            CustomPopupUI.useRibbon = useRibbon;
        }

        private void ClosePopup()
        {
            if (ControllerHelper.rootUI != null)
            {
                ControllerHelper.rootUI.OnOrOffMenu(Of<CustomPopupUI>());
                return;
            }
            MainMenuLogic mainMenuLogic = FindObjectOfType<MainMenuLogic>();
            if (mainMenuLogic != null)
            {
                mainMenuLogic.HideGeneralPopup();
            }
        }

        public override void HardwareBackButtonPressed()
        {
            if (popupMode != 0)
            {
                NegativeButtonClicked();
            }
            else
            {
                PositiveButtonClicked();
            }
        }

        public void PositiveButtonClicked()
        {
            if (ShouldWeHandleButtonPress())
            {
                ControllerHelper.audioManager.PlayButtonClick();
                if (positiveButtonAction != null)
                {
                    positiveButtonAction.Invoke();
                    positiveButtonAction = null;
                }
                ClosePopup();
            }
        }

        public void NegativeButtonClicked()
        {
            if (ShouldWeHandleButtonPress())
            {
                ControllerHelper.audioManager.PlayButtonClick();
                if (negativeButtonAction != null)
                {
                    negativeButtonAction.Invoke();
                    negativeButtonAction = null;
                }
                ClosePopup();
            }
        }
    }
}
