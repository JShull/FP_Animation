namespace FuzzPhyte.Utility.Animation.Tests.Editor
{
    using System.Collections;
    using System.Text.RegularExpressions;
    using FuzzPhyte.Utility.Animation.Timeline;
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Playables;
    using UnityEngine.TestTools;
    using UnityEngine.Timeline;

    public class FPActivationPlaybackTests
    {
        [UnityTest]
        public IEnumerator PlaybackActivatesInitiallyInactiveBoundReceiver()
        {
            yield return new EnterPlayMode();

            var directorObject = new GameObject("Activation Test Director");
            var target = new GameObject("Initially Inactive Receiver");
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            try
            {
                var director = directorObject.AddComponent<PlayableDirector>();
                director.playOnAwake = false;
                director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
                director.extrapolationMode = DirectorWrapMode.Hold;
                director.playableAsset = timeline;

                var receiver = target.AddComponent<FPActivationReceiver>();
                receiver.Director = director;
                target.SetActive(false);

                var track = timeline.CreateTrack<FPActivationTrack>(null, "Activation");
                director.SetGenericBinding(track, receiver);
                track.CreateMarker<FPActivationMarker>(0);
                timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                timeline.fixedDuration = 0.25;

                director.Play();
                double deadline = Time.realtimeSinceStartupAsDouble + 5;
                while (!target.activeSelf && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;

                Assert.That(target.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(timeline);
            }

            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator PlaybackActivatesOverrideTargetAndReportsInactiveParent()
        {
            yield return new EnterPlayMode();

            var directorObject = new GameObject("Activation Test Director");
            var inactiveParent = new GameObject("Activation Test Parent");
            inactiveParent.SetActive(false);
            var target = new GameObject("Activation Test Target");
            target.transform.SetParent(inactiveParent.transform);
            target.SetActive(false);
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            try
            {
                var director = directorObject.AddComponent<PlayableDirector>();
                director.playOnAwake = false;
                director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
                director.extrapolationMode = DirectorWrapMode.Hold;
                director.playableAsset = timeline;

                var receiver = directorObject.AddComponent<FPActivationReceiver>();
                receiver.Director = director;
                var settings = new SerializedObject(receiver);
                settings.FindProperty("logNotifications").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();

                var track = timeline.CreateTrack<FPActivationTrack>(null, "Activation");
                director.SetGenericBinding(track, receiver);
                var marker = track.CreateMarker<FPActivationMarker>(0.05);
                marker.UseTrackBindingTarget = false;
                marker.OverrideTarget = new ExposedReference<GameObject> { defaultValue = target };
                timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                timeline.fixedDuration = 0.25;

                LogAssert.Expect(LogType.Log, new Regex(@"\[FP Activation\] Activate .*targeted 'Activation Test Target' \(activeSelf False -> True, activeInHierarchy=False\)\."));
                director.Play();
                double deadline = Time.realtimeSinceStartupAsDouble + 5;
                while (!target.activeSelf && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;

                Assert.That(target.activeSelf, Is.True);
                Assert.That(target.activeInHierarchy, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(directorObject);
                Object.DestroyImmediate(inactiveParent);
                Object.DestroyImmediate(timeline);
            }

            yield return new ExitPlayMode();
        }
    }
}
