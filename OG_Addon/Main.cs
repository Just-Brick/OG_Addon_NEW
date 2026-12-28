using Harmony;
using Il2Cpp;
using Il2CppInterop.Runtime.Injection;
using MelonLoader;
using OG_Addon.UI;
using OG_Addon.WorldEditor;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Policy;
using UnityEngine;
using static Il2CppInterop.Runtime.Il2CppType;

namespace OG_Addon
{
    public class Main : MelonMod
    {

        public override void OnLateInitializeMelon()
        {
            //UserIdent.IdentityPoolId = string.Empty;
            ConfigData.globalChatMessagePriceInGems = 1000;
            ConfigData.globalMessageExperienceLevelLimit = 10;
            //ConfigData.loungeWorldNameShort = "WORLD";
            //ConfigData.loungeWorldExtensions[0] = string.Empty;


            //AsynchronousClient.serverAddress = "brickssoftgamesserviceogps.online";
            //BuildHelper.productionEndpoint = "brickssoftgamesserviceogps.online";
            BuildHelper.developmentEndpoint = /*"devserver.brickssoftportalworldsgameogps.pw"*/"127.0.0.1";
            AsynchronousClient.serverAddress = "82.153.118.24";
            BuildHelper.productionEndpoint = "82.153.118.24";
#if DEBUG
            MelonLogger.Warning("This is DEBUG build of mod. You will be connected to localhost.");

            //---------  Uncomment for local server
            AsynchronousClient.serverAddress = "127.0.0.1";
            //---------
#endif

        }

        public override void OnApplicationStart()
        {
            Patches.ResourcePatcher.LoadLocalResourcesCSV();
            //MelonLoader.MelonCoroutines.Start(Globals.coroutines.LoadSpriteFromURL("http://brickssoftgamesserviceogps.online/opal1.png", HideFlags.DontUnloadUnusedAsset));
            //MelonLoader.MelonCoroutines.Start(Globals.coroutines.LoadSpriteFromURL("http://brickssoftgamesserviceogps.online/opal2.png", HideFlags.DontUnloadUnusedAsset));
            //MelonLoader.MelonCoroutines.Start(Globals.coroutines.LoadSpriteFromURL("http://brickssoftgamesserviceogps.online/opal3.png", HideFlags.DontUnloadUnusedAsset));
            //MelonLoader.MelonCoroutines.Start(Globals.coroutines.LoadSpriteFromURL("http://brickssoftgamesserviceogps.online/opal4.png", HideFlags.DontUnloadUnusedAsset));
            //MelonLoader.MelonCoroutines.Start(Globals.coroutines.LoadSpriteFromURL("http://brickssoftgamesserviceogps.online/opal5.png", HideFlags.DontUnloadUnusedAsset));
            //MelonLoader.MelonCoroutines.Start(Globals.coroutines.LoadSpriteFromURL("http://brickssoftgamesserviceogps.online/stoneopal0.png", HideFlags.DontUnloadUnusedAsset));
            //MelonLoader.MelonCoroutines.Start(Globals.coroutines.LoadSpriteFromURL("http://brickssoftgamesserviceogps.online/stoneopal100.png", HideFlags.DontUnloadUnusedAsset));

        }

        public override void OnInitializeMelon()
        {
            ClassInjector.RegisterTypeInIl2Cpp<CustomPopupUI>();
        }
        
        public override void OnUpdate()
        {
            Shortcuts.UpdateCameraAndHelp();
            if (!EditorHelp.IsOpen)
            {
                ShortcutHandler.ScortcutUpdate();
                HotbarHistory.Update();
            }
            EditorLogic.UpdatePresence();
        }

        public override void OnSceneWasUnloaded(int buildIndex, string sceneName)
        {
            if (sceneName == SceneLoader.worldSceneName)
            {
                EditorLogic.QuitEditor(remote: true);

                HotbarHistory.Clear();
                EditorLogic.ClearSelectedBlocks();
                EditorLogic.redoStack.Clear();
                EditorLogic.undoStack.Clear();

                SellOMatDataExtensions.CleanupStaleData();
                AnimalDataExtensions.CleanupStaleData();
                Globals.WorldStorage = null!;
            }
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            if (sceneName == SceneLoader.mainMenuSceneName) EditorHelp.CacheTemplate();
            if (sceneName == SceneLoader.worldSceneName)
            {
                Globals.WorldStorage = new StorageScripts.WorldStorage(Globals.worldController);
            }
        }

        public override void OnGUI()
        {
            if (!EditorLogic.IsRunning() || EditorHelp.IsOpen || Event.current.type != EventType.Repaint || ControllerHelper.mainCamera == null) return;

            DrawWorldBoundary();
            labels.Clear();
            if (EditorLogic.IsSelecting() && (EditorLogic.IsPlacing || Input.GetMouseButton(0)))
            {
                Rect rect = EditorLogic.GetSelectionScreenRect();
                Color color = new Color(0.8f, 0.8f, 1f);
                if (EditorLogic.IsPlacing)
                {
                    color = EditorLogic.IsCutting ? new Color(1f, 0.55f, 0.12f) : new Color(0.15f, 1f, 0.65f);
                }

                if (EditorLogic.IsPlacing)
                    EditorLogic.DrawPlacementPreview(rect);
                else
                    UI.UI.DrawScreenRect(rect, new Color(color.r, color.g, color.b, 0.25f));
                UI.UI.DrawScreenRectBorder(rect, EditorLogic.IsPlacing ? 3 : 2, color);
                if (EditorLogic.NoOverwrite) QueueLabel(rect, "No overwrite", color);
            }

            foreach (var peer in EditorLogic.RemoteEditors.Values)
            {
                bool selecting = peer.Start.HasValue && peer.End.HasValue;
                if (!selecting && !peer.Cursor.HasValue) continue;
                Color color = peer.SelectionColor;
                Rect anchor = default;
                if (peer.Cursor.HasValue)
                {
                    var point = peer.Cursor.Value;
                    anchor = EditorLogic.GetSelectionScreenRect(point, point);
                    UI.UI.DrawScreenRectBorder(anchor, 2f, color);
                    var center = anchor.center;
                    UI.UI.DrawScreenRect(new Rect(center.x - 6, center.y - 1, 12, 2), color);
                    UI.UI.DrawScreenRect(new Rect(center.x - 1, center.y - 6, 2, 12), color);
                }

                string text = peer.Username;
                if (selecting)
                {
                    var start = peer.Start.Value;
                    var end = peer.End.Value;
                    anchor = EditorLogic.GetSelectionScreenRect(start, end);
                    UI.UI.DrawScreenRect(anchor, new Color(color.r, color.g, color.b, 0.18f));
                    UI.UI.DrawScreenRectBorder(anchor, 2f, color);
                    text += $" (x {Math.Abs(end.x - start.x) + 1} y {Math.Abs(end.y - start.y) + 1})";
                }
                QueueLabel(anchor, text, color);
            }

            // Draw labels last so another editor's selection cannot tint the text.
            foreach (var label in labels)
            {
                var r = label.Bounds;
                UI.UI.DrawScreenRect(r, new Color(0f, 0f, 0f, 0.8f));
                UI.UI.DrawScreenRect(new Rect(r.x, r.y, 3f, r.height), label.Color);
                labelStyle.normal.textColor = label.Color;
                labelStyle.hover.textColor = label.Color;
                GUI.Label(new Rect(r.x + 7, r.y + 3, r.width - 10, r.height), label.Text, labelStyle);
            }
        }

        private static void DrawWorldBoundary()
        {
            var world = Globals.world;
            if (world == null) return;

            var camera = ControllerHelper.mainCamera;
            var cursor = camera.ScreenToWorldPoint(Input.mousePosition);
            float left = world.worldBoundsLeftX, right = world.worldBoundsRightX;
            float bottom = world.worldBoundsBottomY, top = world.worldBoundsTopY;
            bool outsideX = cursor.x < left || cursor.x > right;
            bool outsideY = cursor.y < bottom || cursor.y > top;
            if (!outsideX && !outsideY) return;

            var lower = camera.WorldToScreenPoint(new Vector3(left, bottom, 0f));
            var upper = camera.WorldToScreenPoint(new Vector3(right, top, 0f));
            float yTop = Screen.height - upper.y;
            float yBottom = Screen.height - lower.y;
            const float pulseSeconds = 1.6f;
            float pulse = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * (2f * Mathf.PI / pulseSeconds));
            var color = Color.Lerp(new Color(0.76f, 0.24f, 0.25f, 0.55f),
                new Color(1f, 0.65f, 0.57f, 0.85f), pulse);
            const float width = 2f;

            if (outsideX)
            {
                float x = cursor.x < left ? lower.x : upper.x;
                UI.UI.DrawScreenRect(new Rect(x - width / 2, yTop, width, yBottom - yTop), color);
            }
            if (outsideY)
            {
                float y = cursor.y < bottom ? yBottom : yTop;
                UI.UI.DrawScreenRect(new Rect(lower.x, y - width / 2, upper.x - lower.x, width), color);
            }
        }

        private readonly List<(Rect Bounds, Color Color, string Text)> labels = new List<(Rect, Color, string)>();
        private GUIStyle labelStyle;

        private void QueueLabel(Rect area, string text, Color color)
        {
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle()
                {
                    richText = false,
                    wordWrap = false,
                    fontSize = 14,
                    clipping = TextClipping.Clip
                };
            }

            const float margin = 5f;
            float width = Mathf.Min(Screen.width - 2 * margin, labelStyle.CalcSize(GUIContent.Temp(text)).x + 14);
            float height = 23f;
            float maxX = Screen.width - margin - width;
            float maxY = Screen.height - margin - height;
            float x = Mathf.Clamp(area.xMin, margin, maxX);
            float y = area.yMin - height - 2;
            if (y < margin && area.yMax >= 0 && area.yMax + height + 2 <= Screen.height - margin)
                y = area.yMax + 2;

            // When the whole rectangle is off screen, pin the tag to the nearest edge.
            if (area.xMax < 0 || area.xMin > Screen.width)
                y = area.center.y - height / 2;
            if (area.yMax < 0 || area.yMin > Screen.height)
                x = area.center.x - width / 2;
            var bounds = new Rect(Mathf.Clamp(x, margin, maxX), Mathf.Clamp(y, margin, maxY), width, height);
            float step = bounds.y > maxY / 2 ? -height - 2 : height + 2;

            for (int i = 0; i < labels.Count; i++)
            {
                if (!bounds.Overlaps(labels[i].Bounds)) continue;
                if (bounds.y + step < margin || bounds.y + step > maxY) break;
                bounds.y += step;
                i = -1;
            }
            labels.Add((bounds, color, text));
        }
    }
}
