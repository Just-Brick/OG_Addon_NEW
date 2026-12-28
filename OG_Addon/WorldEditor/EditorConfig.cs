namespace OG_Addon.WorldEditor
{
    public static class EditorConfig
    {
        public const float CameraSpeed = 2.8f;
        public const float FastMultiplier = 3f;
        public const float PanUnitsPerPixel = 0.005f;

        public const float PresenceCooldown = 0.05f;
        public const float PresenceRefresh = 1f;
        public const float PresenceTimeout = 4f;

        public const float HelpScale = 0.70f;
        public const string HelpTitle = "WORLD EDITOR";
        public const string HelpText =
@"You can only edit a world if you have <color=#FFBC87><b>Full Rights</b></color> in its World Lock and at your current position. Inside a small lock, you need Full Rights to build. Only its owner can remove it.

You can also build a world with your friends!

<align=center><color=#FFD36A><b>BUILD & SELECT</b></color></align>
<color=#80DFFF>Ctrl + E</color>  Open the block picker.
<color=#80DFFF>Ctrl + Shift + Middle Click</color>  Pick a block from the world.
<color=#80DFFF>Left Click</color>  Use the selected tool on one tile.
<color=#80DFFF>Left Drag</color>  Select an area. Release to apply the tool. Use the fist to clear blocks.
<color=#80DFFF>Space</color>  Rotate the selection clockwise around the cursor.
<color=#80DFFF>Right Click</color>  Use the wrench.

<align=center><color=#FFD36A><b>COPY & MOVE</b></color></align>
While selecting, <b>keep the left mouse button down</b> and press <color=#80DFFF>Ctrl + C</color> to copy or <color=#80DFFF>Ctrl + X</color> to cut. Release the button and move the preview.

<color=#80DFFF>Space</color>  Rotate 90° clockwise.
<color=#80DFFF>X / Y</color>  Flip left to right / top to bottom.
<color=#80DFFF>Left Click</color>  Place the structure.
<color=#80DFFF>Right Click</color>  Cancel. A cut leaves the original intact until you place it.

<align=center><color=#FFD36A><b>NO OVERWRITE</b></color></align>
Hold <color=#80DFFF>Alt</color> while placing to protect occupied layers. <color=#FF8585>Red cells</color> show conflicts.
<b>Copy</b> skips occupied layers. <b>Cut</b> cancels the entire move if any layer conflicts.

<align=center><color=#FFD36A><b>CAMERA</b></color></align>
<color=#80DFFF>Movement keys</color>  Move the camera. Hold <color=#80DFFF>Shift</color> for 3x speed.
<color=#80DFFF>Middle Drag</color>  Pan the camera.
<color=#80DFFF>Mouse Wheel</color>  Zoom in or out.

<align=center><color=#FFD36A><b>SHORTCUTS</b></color></align>
<color=#80DFFF>Mouse 4 / Mouse 5</color>  Go back or forward through recent blocks. Missing blocks are skipped.
<color=#80DFFF>Ctrl + Z / Ctrl + Y</color>  Undo / Redo.
<color=#80DFFF>Ctrl + Shift + E</color>  Enter or exit the editor.
<color=#80DFFF>F1</color>  Open this guide again.

<align=center><color=#FFD36A><b>TIPS</b></color></align>
Start your copy or cut with the cursor on the corner you want to keep fixed. Rotations and flips keep that tile under the cursor.

A pulsing red line marks the edge of the world.

<color=#FFBC87>Items granted by the editor are temporary. They leave your inventory when you exit.</color>";
    }
}
