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
    using UnityEditor.Timeline;
    using UnityEngine;
    using UnityEngine.Timeline;

    [CustomTimelineEditor(typeof(FPActivationEvent))]
    public class FPActivationEventDrawer : MarkerEditor
    {
        private static readonly Color EventColor = new Color(1f, 0.82f, 0.1f);

        public override void DrawOverlay(IMarker marker, MarkerUIStates uiState, MarkerOverlayRegion region)
        {
            FPActivationMarkerDrawer.DrawTriangle(region.markerRegion, EventColor);
        }
    }
}
