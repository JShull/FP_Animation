namespace FuzzPhyte.Utility.Animation.Timeline
{
    using UnityEngine;
    using UnityEngine.Playables;
    using UnityEngine.Timeline;

    public enum FPActivationCommand
    {
        Activate = 0,
        Deactivate = 1
    }

    [TrackBindingType(typeof(FPActivationReceiver))]
    [TrackColor(0.15f,0.55f,0.95f)]
    public class FPActivationTrack : MarkerTrack
    {
        public override bool CanCreateTrackMixer()
        {
            return base.CanCreateTrackMixer() || (Application.isPlaying && GetMarkerCount() > 0);
        }

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var mixer = ScriptPlayable<ActivationNotificationRelay>.Create(graph, inputCount);
            mixer.GetBehaviour().Track = this;
            return mixer;
        }

        private sealed class ActivationNotificationRelay : PlayableBehaviour, INotificationReceiver
        {
            internal FPActivationTrack Track;
            private PlayableOutput output;
            private PlayableDirector director;

            public override void OnGraphStart(Playable playable)
            {
                if (!Application.isPlaying || output.IsOutputValid())
                    return;

                var graph = playable.GetGraph();
                director = graph.GetResolver() as PlayableDirector;
                if (director == null)
                    return;

                // A managed graph receiver stays available while the bound GameObject is inactive.
                for (int index = 0; index < graph.GetOutputCount(); index++)
                {
                    var candidate = graph.GetOutput(index);
                    if (candidate.GetReferenceObject() != Track)
                        continue;

                    output = candidate;
                    output.AddNotificationReceiver(this);
                    break;
                }
            }

            public void OnNotify(Playable origin, INotification notification, object context)
            {
                if (notification is not FPActivationMarker marker || marker.parent != Track || director == null)
                    return;

                var binding = director.GetGenericBinding(Track);
                var receiver = binding as FPActivationReceiver;
                if (binding is GameObject gameObject)
                    receiver = gameObject.GetComponent<FPActivationReceiver>();

                if (receiver != null)
                    receiver.ReceiveMarker(marker);
            }
        }
    }
}
