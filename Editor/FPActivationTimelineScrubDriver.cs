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
    using UnityEngine.Playables;

    [InitializeOnLoad]
    public static class FPActivationTimelineScrubDriver
    {
        private static PlayableDirector _lastDirector;
        private static double _lastTime = double.NaN;

        // Helps avoid hammering rebuilds when Timeline repaints
        private const double kEpsilon = 0.0001;

        static FPActivationTimelineScrubDriver()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += FPActivationReceiver.RestorePreviewActiveStates;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
                FPActivationReceiver.RestorePreviewActiveStates();
        }

        private static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var window = TimelineEditor.GetWindow();
            var director = window != null ? TimelineEditor.inspectedDirector : null;
            if (!ReferenceEquals(director, _lastDirector))
            {
                if (!ReferenceEquals(_lastDirector, null))
                    FPActivationReceiver.RestorePreviewActiveStates();

                _lastDirector = director;
                _lastTime = double.NaN;
            }

            if (director == null)
                return;

            // Query current playhead time from the Timeline window playback controls
            double time;
            try
            {
                time = window.playbackControls.GetCurrentTime();
            }
            catch
            {
                // Window can be in a transient state (domain reload/closing)
                return;
            }

            bool timeChanged = double.IsNaN(_lastTime) || System.Math.Abs(time - _lastTime) > kEpsilon;

            if (!timeChanged)
                return;

            _lastTime = time;

            RebuildAllReceiversForDirector(director, time);
        }

        private static void RebuildAllReceiversForDirector(PlayableDirector director, double time)
        {
            // Find receivers in loaded scenes (including inactive)
            var recievers = Object.FindObjectsByType<Timeline.FPActivationReceiver>(FindObjectsInactive.Include);
            //var recievers = Object.FindObjectsByType<FuzzPhyte.Utility.Animation.Timeline.FPActivationReceiver>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            foreach (var r in recievers)
            {
                if (r == null) continue;


                if (r.Director != director) continue;

                if (!r.ApplyDuringEvaluate) continue;

                r.RebuildToTime(time);
            }
        }
    }
}
