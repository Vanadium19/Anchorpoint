using System;
using ComponentsModule;
using UtilsModule;

namespace RandomEventsModule
{
    public class RandomEventNotifier : IRandomEventNotifier, IPlayerNotificationService
    {
        public event Action<RandomEventNotificationMessage> MessageRequested;

        public void Show(string localizationKey, float durationSeconds)
        {
            if (string.IsNullOrEmpty(localizationKey))
                return;

            MessageRequested?.Invoke(new RandomEventNotificationMessage(LocalizedText.Get(localizationKey), durationSeconds));
        }

        public void ShowFormatted(string localizationKey, float durationSeconds, params object[] args)
        {
            if (string.IsNullOrEmpty(localizationKey))
                return;

            MessageRequested?.Invoke(new RandomEventNotificationMessage(LocalizedText.GetFormatted(localizationKey, args), durationSeconds));
        }

        public void ShowMessage(string message, float durationSeconds)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            MessageRequested?.Invoke(new RandomEventNotificationMessage(message, durationSeconds));
        }
    }
}
