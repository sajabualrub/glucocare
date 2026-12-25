using System;
using System.Collections;
using System.Collections.Generic;
using GlucoCare.App.Persistence;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using UnityEngine;

namespace GlucoCare.App.Reminders
{
    /// <summary>Platform notification API (device builds) or a recorder (Editor/desktop).</summary>
    public interface INotificationBackend
    {
        bool CanDeliver { get; }
        void Initialize(string channelName, string channelDescription);
        IEnumerator RequestPermission(Action<bool> done);
        void CancelAll();
        void Schedule(int id, DateTime fireAt, string title, string body);
    }

    /// <summary>
    /// Editor/desktop: nothing can be delivered. Records what would be scheduled so the planning
    /// logic can be checked in QC; "permission" is simulated as granted.
    /// </summary>
    public sealed class RecordingNotificationBackend : INotificationBackend
    {
        public readonly List<(int id, DateTime at, string title, string body)> Scheduled = new List<(int, DateTime, string, string)>();
        public bool CanDeliver => false;
        public void Initialize(string channelName, string channelDescription) { }
        public IEnumerator RequestPermission(Action<bool> done) { done(true); yield break; }
        public void CancelAll() => Scheduled.Clear();
        public void Schedule(int id, DateTime fireAt, string title, string body) => Scheduled.Add((id, fireAt, title, body));
    }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
    /// <summary>Unity Mobile Notifications (unified API). NOT VERIFIED ON DEVICE in this phase.</summary>
    public sealed class MobileNotificationBackend : INotificationBackend
    {
        public bool CanDeliver => true;

        public void Initialize(string channelName, string channelDescription)
        {
            var args = Unity.Notifications.NotificationCenterArgs.Default;
            args.AndroidChannelId = "glucocare.reminders";
            args.AndroidChannelName = channelName;
            args.AndroidChannelDescription = channelDescription;
            Unity.Notifications.NotificationCenter.Initialize(args);
        }

        public IEnumerator RequestPermission(Action<bool> done)
        {
            var request = Unity.Notifications.NotificationCenter.RequestPermission();
            while (request.Status == Unity.Notifications.NotificationsPermissionStatus.RequestPending) yield return null;
            done(request.Status == Unity.Notifications.NotificationsPermissionStatus.Granted);
        }

        public void CancelAll() => Unity.Notifications.NotificationCenter.CancelAllScheduledNotifications();

        public void Schedule(int id, DateTime fireAt, string title, string body)
        {
            var n = new Unity.Notifications.Notification { Identifier = id, Title = title, Text = body };
            Unity.Notifications.NotificationCenter.ScheduleNotification(n, new Unity.Notifications.NotificationDateTimeSchedule(fireAt));
        }
    }
#endif

    /// <summary>
    /// Keeps the device's scheduled local notifications in step with the user's reminder settings:
    /// after any change (and on resume or language change) it cancels GlucoCare's pending
    /// notifications and schedules the next ones from <see cref="ReminderPlanner"/>. Notification text
    /// is neutral and names the medication only (never a dose).
    /// </summary>
    public sealed class NotificationService : MonoBehaviour
    {
        IHealthRepository repository;
        IClock clock;
        bool dirty;

        public INotificationBackend Backend { get; private set; }
        public IReadOnlyList<PlannedReminder> LastPlan { get; private set; } = Array.Empty<PlannedReminder>();
        public bool PermissionAllowed => AppState.Data.notificationsAllowed;
        public bool PermissionAsked => AppState.Data.notificationsAsked;
        public event Action Changed;

        public void Initialize(IHealthRepository repo, IClock time)
        {
            repository = repo;
            clock = time;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Backend = new MobileNotificationBackend();
#else
            Backend = new RecordingNotificationBackend();
#endif
            Backend.Initialize(Strings.Get("notify.channel.name"), Strings.Get("notify.channel.description"));
            repository.Changed += c => { if ((c & (HealthDataChange.Medications | HealthDataChange.Reminders)) != 0) dirty = true; };
            Strings.LanguageChanged += () => dirty = true;
            dirty = true;
        }

        void LateUpdate() { if (dirty) Reschedule(); }
        void OnApplicationPause(bool paused) { if (!paused) dirty = true; }

        /// <summary>Asks the OS for permission (call only after the in-app explanation was accepted).</summary>
        public void RequestPermission(Action<bool> done = null) => StartCoroutine(Request(done));

        IEnumerator Request(Action<bool> done)
        {
            bool granted = false;
            yield return Backend.RequestPermission(g => granted = g);
            AppState.Data.notificationsAsked = true;
            AppState.Data.notificationsAllowed = granted;
            AppState.MarkChanged();
            dirty = true;
            done?.Invoke(granted);
            Changed?.Invoke();
        }

        public void Reschedule()
        {
            dirty = false;
            if (repository == null) return;
            var now = clock.Now;
            LastPlan = ReminderPlanner.Plan(repository, now);
            Backend.CancelAll();
            if (PermissionAllowed)
                foreach (var r in LastPlan) Backend.Schedule(r.Id, r.FireAt, Title(r), Body(r));
            Changed?.Invoke();
        }

        public static string Title(PlannedReminder r) =>
            Strings.Get(r.Kind == PlannedReminderKind.Medication ? "notify.med.title" : "notify.glucose.title");

        // Medication name and time only: no dose, no instruction, no health values.
        public static string Body(PlannedReminder r) => r.Kind == PlannedReminderKind.Medication
            ? Strings.Format("notify.med.body", r.MedicationName, AppFormat.Time(r.ForTime))
            : Strings.Format("notify.glucose.body", AppFormat.Time(r.ForTime));
    }
}
