using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OG_Addon.WorldEditor
{
    internal static class EditorHelp
    {
        private static GameObject template;
        private static RectTransform helpRoot;
        private static MainMenuPopup popup;
        internal static bool IsOpen => popup != null && popup.gameObject.activeInHierarchy;

        // The menu pool belongs to a different scene. Never borrow or return its live windows.
        internal static void CacheTemplate()
        {
            if (template != null) return;
            var manager = Object.FindObjectOfType<MainMenuPoolManager>();
            var prefab = manager != null ? manager.prefabPopupWithDescriptionAndClose :
                MainMenuPoolManager.poolPopupWithDescriptionAndClose?.TryCast<GameObjectPool>()?.original;
            if (prefab == null) return;
            template = Object.Instantiate(prefab);
            template.SetActive(false);
            Object.DontDestroyOnLoad(template);
        }

        internal static void Show()
        {
            if (IsOpen) return;
            try
            {
                if (popup == null)
                {
                    CacheTemplate();
                    if (template == null) throw new System.InvalidOperationException("Missing message popup prefab");
                    var instance = Object.Instantiate(template);
                    popup = instance.GetComponent<MainMenuPopup>();
                    if (popup == null)
                    {
                        Object.Destroy(instance);
                        throw new System.InvalidOperationException("Missing MainMenuPopup component");
                    }
                    instance.SetActive(true);
                    popup.pushBackToPool = false;
                    // MainMenuPopup animates both its own transform and its child panel.
                    // Keep the editor scale outside those transforms.
                    var container = new GameObject("EditorHelpRoot", Il2CppType.Of<RectTransform>());
                    helpRoot = container.GetComponent<RectTransform>();
                    helpRoot.SetParent(RootUI.GetParentForMenus(), false);
                    helpRoot.anchorMin = Vector2.zero;
                    helpRoot.anchorMax = Vector2.one;
                    helpRoot.offsetMin = Vector2.zero;
                    helpRoot.offsetMax = Vector2.zero;
                    popup.Init(helpRoot, Screen.width, Screen.height);
                    helpRoot.localScale = Vector3.one * EditorConfig.HelpScale;
                }
                popup.gameObject.SetActive(true);
                helpRoot.SetAsLastSibling();
                popup.labelDescription.richText = true;
                popup.Setup(Popup.Message, title: EditorConfig.HelpTitle, description: EditorConfig.HelpText);
                if (popup.closeButton != null) popup.closeButton.SetActive(true);
                popup.ShowMenu();
            }
            catch (System.Exception ex)
            {
                MelonLoader.MelonLogger.Warning($"Editor guide fallback: {ex.Message}");
                ClearWorld();
                // Direct world entry can bypass the main menu. Collapse the unused illustration.
                var type = Il2CppType.Of<HelpPopupUI>();
                HelpPopupUI.SetInfo(EditorConfig.HelpTitle, EditorConfig.HelpText, null, null);
                Globals.rootUI.OnOrOffMenu(type);
                var help = Globals.rootUI.GetMenufromCache(type)?.TryCast<HelpPopupUI>();
                if (help != null && help.instructionImage != null)
                    help.instructionImage.gameObject.SetActive(false);
            }
        }

        internal static void Close()
        {
            if (IsOpen) popup.CloseButtonClicked();
        }

        internal static void ClearWorld()
        {
            if (popup != null) Object.Destroy(popup.gameObject);
            if (helpRoot != null) Object.Destroy(helpRoot.gameObject);
            helpRoot = null;
            popup = null;
        }
    }
}
