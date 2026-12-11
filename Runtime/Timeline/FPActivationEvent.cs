namespace FuzzPhyte.Utility.Animation.Timeline
{
    using System;
    using UnityEngine;
    using UnityEngine.Playables;
    using UnityEngine.Timeline;

    /// <summary>
    /// Invokes the bound event receiver when Timeline playback reaches this marker.
    /// </summary>
    [Serializable]
    public class FPActivationEvent : Marker, INotification, INotificationOptionProvider
    {
        public PropertyName id => new PropertyName(nameof(FPActivationEvent));

        NotificationFlags INotificationOptionProvider.flags => default;
    }
}
