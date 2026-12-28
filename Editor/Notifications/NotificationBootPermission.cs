using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace PocketKit.Notifications.Editor
{
    /// <summary>
    /// Keeps the permission that puts the plan back after the phone restarts. The notification package asks for it, but
    /// the manifest of another SDK may remove it from every library; only the app's own manifest outranks that.
    /// </summary>
    public sealed class NotificationBootPermission : IPostGenerateGradleAndroidProject
    {
        private const string Permission = "android.permission.RECEIVE_BOOT_COMPLETED";
        private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";

        // After the other manifest steps.
        public int callbackOrder => 1000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var package = Path.Combine(path, "mobilenotifications.androidlib/src/main/AndroidManifest.xml");

            // Not there while "Reschedule on Device Restart" is off in the package's settings.
            if (!File.Exists(package) || !File.ReadAllText(package).Contains(Permission))
                return;

            var launcher = Path.Combine(path, "../launcher/src/main/AndroidManifest.xml");

            if (!File.Exists(launcher))
            {
                Debug.LogWarning("[Notifications] No launcher manifest, notifications may be lost when the phone restarts.");
                return;
            }

            var manifest = new XmlDocument();
            manifest.Load(launcher);

            if (manifest.OuterXml.Contains(Permission))
                return;

            var permission = manifest.CreateElement("uses-permission");
            permission.SetAttribute("name", AndroidNamespace, Permission);
            manifest.DocumentElement.AppendChild(permission);
            manifest.Save(launcher);
        }
    }
}
