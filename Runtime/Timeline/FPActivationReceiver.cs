#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("com.fuzzphyte.utility.animation.editor")]
#endif

namespace FuzzPhyte.Utility.Animation.Timeline
{
    using UnityEngine;
    using System.Collections.Generic;
    using UnityEngine.Playables;
    public class FPActivationReceiver : MonoBehaviour,INotificationReceiver
    {
        [Tooltip("If true, notifications are applied while scrubbing/evaluating in editor too.")]
        public bool ApplyDuringEvaluate = true;
        public PlayableDirector Director;

        public bool DefaultActiveWhenNoMarker = false;

        [SerializeField, Tooltip("Log activation marker handling to the Console during Play Mode.")]
        private bool logNotifications;

#if UNITY_EDITOR
        private static readonly Dictionary<GameObject, bool> PreviewActiveStates = new();
        private static bool restoringPreview;

        internal static void RestorePreviewActiveStates()
        {
            restoringPreview = true;
            try
            {
                foreach (var entry in PreviewActiveStates)
                {
                    if (entry.Key != null && entry.Key.activeSelf != entry.Value)
                        entry.Key.SetActive(entry.Value);
                }
            }
            finally
            {
                PreviewActiveStates.Clear();
                restoringPreview = false;
            }
        }
#endif

        #region Public Methods for Editor Scrubbing
        /// <summary>
        /// Rebuilds activation for editor scrubbing using the last applicable marker
        /// for each target or the receiver's default before its first marker.
        /// </summary>
        public void RebuildToTime(double timeSeconds)
        {
            if (Director == null) return;
            if (Director.playableAsset is not UnityEngine.Timeline.TimelineAsset timeline) return;

            // Map: target -> last command marker time <= timeSeconds
            var lastMarkerForTarget = new Dictionary<EntityId, FPActivationMarker>();
            var targetLookup = new Dictionary<EntityId, GameObject>();

            foreach (var track in timeline.GetOutputTracks())
            {
                if (track is not FPActivationTrack) continue;

                foreach (var m in track.GetMarkers())
                {
                    if (m is not FPActivationMarker marker) continue;
                    if (!marker.ApplyDuringEvaluate) continue;

                    var target = ResolveTarget(Director, marker);
                    if (target == null) continue;

                    //int id = target.GetInstanceID();
                    var id = target.GetEntityId();
                    targetLookup[id] = target;

                    // Only markers at or before timeSeconds participate
                    if (marker.time > timeSeconds) continue;

                    if (!lastMarkerForTarget.TryGetValue(id, out var existing) || marker.time >= existing.time)
                    {
                        lastMarkerForTarget[id] = marker;
                    }
                }
            }

            // Apply deterministic state per target
            foreach (var kvp in targetLookup)
            {
                EntityId id = kvp.Key;
                var target = kvp.Value;

                if (lastMarkerForTarget.TryGetValue(id, out var marker))
                {
                    // Last marker wins: Activate => true, Deactivate => false
                    bool next = marker.Command == FPActivationCommand.Activate;
                    SetTargetActive(target, next);
                }
                else
                {
                    // No markers before this time => default state
                    SetTargetActive(target, DefaultActiveWhenNoMarker);
                }
            }
        }
        #endregion

        /// <summary>
        /// INotificationReceiver implementation
        /// </summary>
        /// <param name="origin"></param>
        /// <param name="notification"></param>
        /// <param name="context"></param>
        public void OnNotify(Playable origin, INotification notification, object context)
        {
            if (notification is not FPActivationMarker marker)
                return;

            // FP Activation Track routes runtime markers through its graph receiver.
            if (Application.isPlaying && marker.parent is FPActivationTrack &&
                origin.IsValid() && origin.GetGraph().GetResolver() is PlayableDirector)
            {
                return;
            }

            ReceiveMarker(marker);
        }

        internal void ReceiveMarker(FPActivationMarker marker)
        {
            bool shouldLog = logNotifications && Application.isPlaying;

            if (Director == null)
            {
                if (shouldLog)
                    LogNotification(marker, "Skipped because the receiver's Director is unassigned.");
                return;
            }

            if (Director.state != PlayState.Playing && (!ApplyDuringEvaluate || !marker.ApplyDuringEvaluate))
            {
                if (shouldLog)
                {
                    LogNotification(marker, $"Skipped while Director '{Director.name}' is {Director.state}. " +
                        $"Apply During Evaluate is receiver={ApplyDuringEvaluate}, marker={marker.ApplyDuringEvaluate}.");
                }
                return;
            }

            GameObject target = ResolveTarget(Director, marker);
            if (target == null)
            {
                if (shouldLog)
                {
                    string targetSource = marker.UseTrackBindingTarget ? "track binding or override" : "override";
                    LogNotification(marker, $"Skipped because the {targetSource} did not resolve to a GameObject on Director '{Director.name}'.");
                }
                return;
            }

            bool wasActive = target.activeSelf;
            ApplyCommand(target, marker);

            if (shouldLog && target != null)
            {
                LogNotification(marker, $"Director '{Director.name}' targeted '{target.name}' " +
                    $"(activeSelf {wasActive} -> {target.activeSelf}, activeInHierarchy={target.activeInHierarchy}).");
            }
        }

        private void LogNotification(FPActivationMarker marker, string message)
        {
            Debug.Log($"[FP Activation] {marker.Command} at {marker.time:F3}s on '{marker.parent?.name}'. {message}", this);
        }

        protected GameObject ResolveTarget(PlayableDirector director, FPActivationMarker marker)
        {
            if (director == null) return null;

            // 1) Track binding target (Activate Track-style)
            if (marker.UseTrackBindingTarget)
            {
                var track = marker.parent; // Marker -> parent TrackAsset
                if (track != null)
                {
                    var binding = director.GetGenericBinding(track);

                    if (binding is GameObject go)
                    {
                        
                        return go;
                    }

                    if (binding is Component c)
                    {
                       
                        return c.gameObject;
                    }    
                }
                

                // Fallback: if user enabled track binding but didn’t bind, try override (if set)
                var fallback = marker.OverrideTarget.Resolve(director);
                if (fallback != null)
                {
                    return fallback;
                }

                return null;
            }

            // 2) Per-marker override target
            var overrideTarget = marker.OverrideTarget.Resolve(director);

            return overrideTarget;
        }

        
        protected void ApplyCommand(GameObject target, FPActivationMarker marker)
        {

            bool current = target.activeSelf;
            
            bool next = current;
            switch (marker.Command)
            {
                case FPActivationCommand.Activate:
                    next = true;
                    break;
                case FPActivationCommand.Deactivate:
                    next = false;
                    break;
            }

            SetTargetActive(target, next);
        }

        private static void SetTargetActive(GameObject target, bool active)
        {
            if (target.activeSelf == active)
                return;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                if (restoringPreview || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
                    return;

                if (PreviewActiveStates.TryGetValue(target, out var originalActive))
                {
                    if (active == originalActive)
                        PreviewActiveStates.Remove(target);
                }
                else
                {
                    PreviewActiveStates.Add(target, target.activeSelf);
                }
            }
#endif

            target.SetActive(active);
        }
    }
}
