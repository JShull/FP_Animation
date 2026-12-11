namespace FuzzPhyte.Utility.Animation.Tests.Editor
{
    using System.Collections;
    using FuzzPhyte.Utility.Animation.Timeline;
    using NUnit.Framework;
    using UnityEditor;
    using UnityEditor.Timeline;
    using UnityEngine;
    using UnityEngine.Playables;
    using UnityEngine.TestTools;
    using UnityEngine.Timeline;

    public class FPActivationPreviewTests
    {
        private const string RestoredKey = "FuzzPhyte.Animation.Tests.ActivationPreviewRestored";

        [UnityTest]
        public IEnumerator PreviewRestoresBothActiveStatesBeforePlayMode()
        {
            if (!Application.isPlaying)
                PreviewActivationMarkers();

            yield return new EnterPlayMode();

            bool restored = SessionState.GetBool(RestoredKey, false);
            SessionState.EraseBool(RestoredKey);
            Assert.That(restored, Is.True, "The targets should have their original states before playback starts.");

            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator SelectingAnotherObjectRestoresPreviewState()
        {
            var directorObject = new GameObject("Activation Preview Test Director");
            var target = new GameObject("Initially Inactive");
            target.SetActive(false);
            var otherObject = new GameObject("Unrelated Selection");
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            var originalSelection = Selection.objects;
            bool hadWindow = TimelineEditor.GetWindow() != null;
            var window = TimelineEditor.GetOrCreateWindow();
            var previousDirector = TimelineEditor.inspectedDirector;
            var previousAsset = TimelineEditor.inspectedAsset;
            bool wasLocked = window.locked;

            try
            {
                var receiver = CreateReceiver(directorObject, timeline);
                var track = timeline.CreateTrack<FPActivationTrack>(null, "Activation Preview");
                receiver.Director.SetGenericBinding(track, receiver);
                AddMarker(track, target, FPActivationCommand.Activate);
                timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                timeline.fixedDuration = 1;

                window.locked = false;
                Selection.activeGameObject = directorObject;
                window.SetTimeline(receiver.Director);
                window.playbackControls.SetCurrentTime(0.75);
                yield return null;
                yield return null;
                Assert.That(target.activeSelf, Is.True, "Scrubbing should activate the target.");

                Selection.activeGameObject = otherObject;
                yield return null;
                yield return null;
                Assert.That(TimelineEditor.inspectedDirector, Is.Null);
                Assert.That(target.activeSelf, Is.False, "Leaving the Timeline should restore the target.");
            }
            finally
            {
                Selection.objects = originalSelection;
                if (!hadWindow)
                    window.Close();
                else
                {
                    window.locked = wasLocked;
                    if (previousDirector != null)
                        window.SetTimeline(previousDirector);
                    else
                        window.SetTimeline(previousAsset);
                }

                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(otherObject);
                Object.DestroyImmediate(timeline);
            }
        }

        private static void PreviewActivationMarkers()
        {
            var directorObject = new GameObject("Activation Preview Test Director");
            var inactiveTarget = new GameObject("Initially Inactive");
            inactiveTarget.SetActive(false);
            var activeTarget = new GameObject("Initially Active");
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            try
            {
                var receiver = CreateReceiver(directorObject, timeline);
                var track = timeline.CreateTrack<FPActivationTrack>(null, "Activation Preview");
                receiver.Director.SetGenericBinding(track, receiver);
                AddMarker(track, inactiveTarget, FPActivationCommand.Activate);
                AddMarker(track, activeTarget, FPActivationCommand.Deactivate);

                receiver.RebuildToTime(0.5);
                Assert.That(inactiveTarget.activeSelf, Is.True);
                Assert.That(activeTarget.activeSelf, Is.False);

                SessionState.EraseBool(RestoredKey);
                EditorApplication.playModeStateChanged += CheckRestoredState;
            }
            catch
            {
                DestroyTestObjects();
                throw;
            }

            void CheckRestoredState(PlayModeStateChange state)
            {
                if (state != PlayModeStateChange.ExitingEditMode)
                    return;

                EditorApplication.playModeStateChanged -= CheckRestoredState;
                SessionState.SetBool(RestoredKey, !inactiveTarget.activeSelf && activeTarget.activeSelf);
                DestroyTestObjects();
            }

            void DestroyTestObjects()
            {
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(inactiveTarget);
                Object.DestroyImmediate(activeTarget);
                Object.DestroyImmediate(timeline);
            }
        }

        private static FPActivationReceiver CreateReceiver(GameObject directorObject, TimelineAsset timeline)
        {
            var director = directorObject.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.playableAsset = timeline;
            var receiver = directorObject.AddComponent<FPActivationReceiver>();
            receiver.Director = director;
            return receiver;
        }

        private static void AddMarker(FPActivationTrack track, GameObject target, FPActivationCommand command)
        {
            var marker = track.CreateMarker<FPActivationMarker>(0.5);
            marker.Command = command;
            marker.UseTrackBindingTarget = false;
            marker.OverrideTarget = new ExposedReference<GameObject> { defaultValue = target };
        }
    }
}
