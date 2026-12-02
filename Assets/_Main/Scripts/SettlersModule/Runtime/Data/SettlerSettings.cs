using System;
using System.Collections.Generic;
using InventoryModule;
using UnityEngine;
using UtilsModule;

namespace SettlersModule
{
    [Serializable]
    public sealed class SettlerSettings
    {
        [Header("Identity")]
        [SerializeField] private string settlerId;
        [SerializeField] private string displayName = "Survivor";
        [SerializeField] private string nameKey;

        [Header("Dialogue")]
        [SerializeField] private string greetingKey;
        [SerializeField] private string acceptanceKey;
        [SerializeField] private string refusalKey;
        [SerializeField] private string invitationOptionKey = "settler_invite_option";
        [SerializeField] private string leaveOptionKey = "settler_leave_option";
        [SerializeField] private string continueOptionKey = "settler_continue_option";
        [SerializeField] private string greetingFallback = "Привет. Я остался один. Поможешь мне добраться до базы?";
        [SerializeField] private string acceptanceFallback = "Спасибо! Я пойду с тобой.";
        [SerializeField] private string refusalFallback = "У меня недостаточно ресурсов. Может, вернёшься позже?";
        [SerializeField] private string partyFullFallback = "Ты уже сопровождаешь достаточно людей.";
        [SerializeField] private string followUnavailableFallback = "Я пока не могу добраться до тебя. Попробуй немного позже.";
        [SerializeField] private string invitationOptionFallback = "Пойдём со мной на базу";
        [SerializeField] private string leaveOptionFallback = "Уйти";
        [SerializeField] private string continueOptionFallback = "Понятно";

        [Header("Resident Dialogue")]
        [SerializeField] private List<string> residentDialogueKeys = new();
        [SerializeField] private List<string> residentDialogueFallbacks = new()
        {
            "Хорошо, что мы добрались до базы.",
            "Здесь намного спокойнее, чем на вылазке.",
            "Надеюсь, скоро станет безопаснее."
        };

        [Header("Interaction")]
        [SerializeField, Min(0.5f)] private float interactionRadius = 2f;
        [SerializeField, Min(1f)] private float exitRadius = 4f;
        [SerializeField, Min(1f)] private float turnSpeed = 360f;

        [Header("Companion")]
        [SerializeField, Min(1)] private int maxHealth = 50;

        [Header("Recruitment")]
        [SerializeField] private bool requiresPayment;
        [SerializeField] private ItemDataSo paymentItem;
        [SerializeField, Min(1)] private int paymentCount = 1;

        public string SettlerId => settlerId;
        public string DisplayName => Resolve(nameKey, displayName);
        public string Greeting => Resolve(greetingKey, greetingFallback);
        public string Acceptance => Resolve(acceptanceKey, acceptanceFallback);
        public string Refusal => Resolve(refusalKey, refusalFallback);
        public string PartyFullMessage => partyFullFallback;
        public string FollowUnavailableMessage => followUnavailableFallback;
        public string InvitationOption => Resolve(invitationOptionKey, invitationOptionFallback);
        public string LeaveOption => Resolve(leaveOptionKey, leaveOptionFallback);
        public string ContinueOption => Resolve(continueOptionKey, continueOptionFallback);
        public float InteractionRadius => interactionRadius;
        public float ExitRadius => Mathf.Max(exitRadius, interactionRadius);
        public float TurnSpeed => turnSpeed;
        public int MaxHealth => maxHealth;
        public bool RequiresPayment => requiresPayment;
        public ItemDataSo PaymentItem => paymentItem;
        public int PaymentCount => paymentCount;

        public string GetRandomResidentDialogue()
        {
            var keyCount = residentDialogueKeys != null ? residentDialogueKeys.Count : 0;
            var fallbackCount = residentDialogueFallbacks != null ? residentDialogueFallbacks.Count : 0;
            var count = Mathf.Max(keyCount, fallbackCount);

            if (count == 0)
                return "Хорошо, что мы добрались до базы.";

            var index = UnityEngine.Random.Range(0, count);
            var key = index < keyCount ? residentDialogueKeys[index] : null;
            var fallback = index < fallbackCount ? residentDialogueFallbacks[index] : string.Empty;

            if (string.IsNullOrWhiteSpace(fallback))
                fallback = "Хорошо, что мы добрались до базы.";

            return Resolve(key, fallback);
        }

        private static string Resolve(string key, string fallback)
        {
            if (string.IsNullOrWhiteSpace(key))
                return fallback;

            var localized = LocalizedText.Get(key);

            if (string.IsNullOrWhiteSpace(localized) ||
                localized == key ||
                localized.StartsWith("No translation found", StringComparison.OrdinalIgnoreCase))
            {
                return fallback;
            }

            return localized;
        }
    }
}
