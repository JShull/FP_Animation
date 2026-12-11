// Copyright (c) 2026 John B. Shull
// FuzzPhyte LLC is a company associated with John B. Shull
// This file is part of FP_Animation package.
//
// Public license: GNU GPLv3-or-later.
// Commercial/proprietary use requires a separate license from John B. Shull.
//
// See LICENSE.md COMMERCIAL-LICENSE.md, and NOTICE.md.

namespace FuzzPhyte.Utility.Animation.Editor
{
    using FuzzPhyte.Utility.Animation.Timeline;
    using UnityEditor;
    using UnityEditor.Timeline;
    using UnityEngine;
    using UnityEngine.Timeline;
    [CustomTimelineEditor(typeof(FPActivationMarker))]
    public class FPActivationMarkerDrawer:MarkerEditor
    {
        private const float DefaultPadSize = 0.025f;
        private const float DefaultPadScale = 0.75f;

        public float PadSize = DefaultPadSize;
        public float PadScale = DefaultPadScale;
        // --- Colors per command ---
        static Color ColorFor(FPActivationCommand cmd) => cmd switch
        {
            FPActivationCommand.Activate => new Color(0.01f, 0.9f, .25f),
            FPActivationCommand.Deactivate => new Color(1f, 0.25f, 0),
            _ => new Color(0.5f, 0.5f, 0.5f)
        };
        // --- Different built-in icons per command ---
        static Texture2D IconFor(FPActivationCommand cmd)
        {
            // Uses Unity's built-in icon names; swap to your own textures if you prefer.
            // (The "d_" variants pick dark-skin versions.)
            string name = cmd switch
            {
                FPActivationCommand.Activate => "d_Animation.AddKeyframe",
                FPActivationCommand.Deactivate => "d_Animation.AddKeyframe",
                _ => null
            };
            // Prefer your primary mapping, otherwise try reasonable generic fallbacks.
            return TryGetIcon(
                name,
                // generic fallbacks (pick any you like)
                EditorGUIUtility.isProSkin ? "d_PlayButton On" : "PlayButton On",
                "PlayButton On",
                "console.infoicon",
                "UnityEditor.AnimationWindow" // last-ditch; may vary by version
            );
            //return (Texture2D)EditorGUIUtility.IconContent(name).image;
        }
        static Texture2D TryGetIcon(params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                var n = names[i];
                if (string.IsNullOrEmpty(n)) continue;

                // FindTexture is �quiet� compared to IconContent (won�t log errors every draw)
                var tex = EditorGUIUtility.FindTexture(n);
                if (tex != null) return tex;

                // Some icons are only available via IconContent in some versions�still guard it.
                var gc = EditorGUIUtility.IconContent(n);
                if (gc != null && gc.image is Texture2D t2d) return t2d;
            }
            return null;
        }
        public override void DrawOverlay(IMarker marker, MarkerUIStates uiState, MarkerOverlayRegion region)
        {
            if (marker is FPActivationMarker activation)
                DrawTriangle(region.markerRegion, ColorFor(activation.Command), PadSize, PadScale);
        }

        internal static void DrawTriangle(Rect region, Color color, float padSize = DefaultPadSize, float padScale = DefaultPadScale)
        {
            float height = Mathf.Max(6f, region.height - padSize * 2f);
            float halfWidth = Mathf.Min(region.width - padSize * padScale, height * 1.8f) * padScale;
            float centerX = region.center.x;
            float topY = region.y + padSize;

            var left = new Vector3(centerX - halfWidth, topY, 0f);
            var right = new Vector3(centerX + halfWidth, topY, 0f);
            var tip = new Vector3(centerX, topY + height, 0f);

            Handles.BeginGUI();
            using (new Handles.DrawingScope(color))
            {
                Handles.DrawAAConvexPolygon(left, right, tip);
                Handles.color = new Color(0f, 0f, 0f, 0.35f);
                Handles.DrawAAPolyLine(2f, left, right, tip, left);
            }
            Handles.EndGUI();
        }

        // helpers to keep GUI state sane
        private readonly struct GUIColorScope : System.IDisposable
        {
            private readonly Color prev;
            public GUIColorScope(Color c) { prev = GUI.color; GUI.color = c; }
            public void Dispose() { GUI.color = prev; }
        }
        private readonly struct GUIEnabledScope : System.IDisposable
        {
            private readonly bool prev;
            public GUIEnabledScope(bool enabled) { prev = GUI.enabled; GUI.enabled = enabled; }
            public void Dispose() { GUI.enabled = prev; }
        }
    }
}
