namespace FuzzPhyte.Utility.Animation.Tests.Editor
{
    using System.Collections;
    using FuzzPhyte.Utility.Animation.Timeline;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.Playables;
    using UnityEngine.TestTools;
    using UnityEngine.Timeline;

    public class FPActivationEventTests
    {
        [UnityTest]
        public IEnumerator PlaybackInvokesEachMarkerOnItsBoundReceiver()
        {
            yield return new EnterPlayMode();

            var directorObject = new GameObject("Event Test Director");
            var target = new GameObject("Event Test Target");
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();

            try
            {
                var firstReceiver = target.AddComponent<FPActivationEventReceiver>();
                var secondReceiver = target.AddComponent<FPActivationEventReceiver>();
                int firstCalls = 0;
                int secondCalls = 0;
                firstReceiver.OnActivationEvent.AddListener(() => firstCalls++);
                secondReceiver.OnActivationEvent.AddListener(() => secondCalls++);

                var firstTrack = timeline.CreateTrack<FPActivationEventTrack>(null, "First Event");
                firstTrack.CreateMarker<FPActivationEvent>(0.05);
                firstTrack.CreateMarker<FPActivationEvent>(0.20);
                var secondTrack = timeline.CreateTrack<FPActivationEventTrack>(null, "Second Event");
                secondTrack.CreateMarker<FPActivationEvent>(0.10);
                timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                timeline.fixedDuration = 0.35;

                var director = directorObject.AddComponent<PlayableDirector>();
                director.playOnAwake = false;
                director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
                director.extrapolationMode = DirectorWrapMode.None;
                director.playableAsset = timeline;
                director.SetGenericBinding(firstTrack, firstReceiver);
                director.SetGenericBinding(secondTrack, secondReceiver);

                director.time = 0.25;
                director.Evaluate();
                Assert.That(firstCalls, Is.Zero);
                Assert.That(secondCalls, Is.Zero);

                director.Stop();
                director.time = 0;
                director.Play();
                double deadline = Time.realtimeSinceStartupAsDouble + 5;
                while (director.state == PlayState.Playing && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    yield return null;
                }

                Assert.That(director.state, Is.EqualTo(PlayState.Paused), "Timeline did not finish playback.");
                Assert.That(firstCalls, Is.EqualTo(2));
                Assert.That(secondCalls, Is.EqualTo(1));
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
    }
}
