namespace FuzzPhyte.Utility.Animation.Timeline
{
    using UnityEngine;
    using UnityEngine.Events;
    using UnityEngine.Playables;

    [AddComponentMenu("FuzzPhyte/Animation/FP Activation Event Receiver")]
    public class FPActivationEventReceiver : MonoBehaviour, INotificationReceiver
    {
        [Tooltip("Invoked when playback reaches an FP Activation Event marker on a bound track.")]
        public UnityEvent OnActivationEvent = new UnityEvent();

        public void OnNotify(Playable origin, INotification notification, object context)
        {
            if (!Application.isPlaying || notification is not FPActivationEvent marker || marker.parent == null)
            {
                return;
            }

            // Unity sends track notifications to receivers on the bound GameObject.
            if (origin.GetGraph().GetResolver() is PlayableDirector director &&
                director.GetGenericBinding(marker.parent) == this)
            {
                OnActivationEvent?.Invoke();
            }
        }
    }
}
