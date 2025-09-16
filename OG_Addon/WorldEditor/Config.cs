using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace OG_Addon.WorldEditor
{
    public static class Config
    {
        private static float speed = 2.8f;

        public static float GetFreecamSpeed() => Shortcuts.ShiftPressed ? speed * 3.0f : speed;

        public static float mcSpeed = 0.3f;

        public const double SendSelectionRectCooldown = 0.2;
    }
}
