namespace PocketKit.Notifications.Mobile
{
    public static class MobileNotificationPhone
    {
        /// <summary>
        /// The phone the game runs on: Android or iOS with Unity's Mobile Notifications package, a stand in anywhere else.
        /// </summary>
        public static INotificationPhone Create(NotificationRules rules)
        {
#if POCKETKIT_MOBILE_NOTIFICATIONS && UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidNotificationPhone(rules);
#elif POCKETKIT_MOBILE_NOTIFICATIONS && UNITY_IOS && !UNITY_EDITOR
            return new IosNotificationPhone();
#else
            return new EditorNotificationPhone();
#endif
        }
    }
}
