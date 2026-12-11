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

        [SerializeField, Tooltip("Log Timeline event marker handling to the Console during Play Mode.")]
        private bool logNotifications;

        public void OnNotify(Playable origin, INotification notification, object context)
        {
            if (!Application.isPlaying || notification is not FPActivationEvent marker || marker.parent == null)
            {
                return;
            }

            if (!origin.IsValid() || origin.GetGraph().GetResolver() is not PlayableDirector director)
            {
                if (logNotifications)
                    LogNotification(marker, "Skipped because the notification has no Playable Director.");
                return;
            }

            // Unity sends track notifications to receivers on the bound GameObject.
            var binding = director.GetGenericBinding(marker.parent);
            if (binding != this)
            {
                if (logNotifications)
                {
                    string boundObject = binding != null ? $"'{binding.name}' ({binding.GetType().Name})" : "unassigned";
                    LogNotification(marker, $"Skipped because Director '{director.name}' binds this track to {boundObject} instead of this receiver.");
                }
                return;
            }

            if (logNotifications)
            {
                string status = OnActivationEvent == null ? "On Activation Event is null." :
                    $"Invoking On Activation Event with {OnActivationEvent.GetPersistentEventCount()} Inspector listener slots.";
                LogNotification(marker, $"Director '{director.name}' reached its bound receiver. {status}");
            }

            OnActivationEvent?.Invoke();
        }

        private void LogNotification(FPActivationEvent marker, string message)
        {
            Debug.Log($"[FP Activation Event] Marker at {marker.time:F3}s on '{marker.parent.name}'. {message}", this);
        }
    }
}
