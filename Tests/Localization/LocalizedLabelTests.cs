using System.Reflection;
using PocketKit.Localization;
using PocketKit.Localization.DI;
using PocketKit.Localization.Labels;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using VContainer;

namespace PocketKit.Tests
{
    public sealed class LocalizedLabelTests
    {
        private GameObject _object;

        [TearDown]
        public void TearDown()
        {
            Call("OnDisable");
            LocalizedLabels.Use(null);
            LocalizedText.Use(null);
            Object.DestroyImmediate(_object);
        }

        [Test]
        public void ALabelOnTheScreen_FollowsTheLanguage()
        {
            var source = new FakeLanguageSource("en", "tr").With("en", "menu.play", "PLAY").With("tr", "menu.play", "OYNA");
            var builder = new ContainerBuilder();
            builder.RegisterLocalization(source, _ => "en");
            using var container = builder.Build();

            _object = new GameObject("Label");
            var text = _object.AddComponent<TextMeshPro>();
            var label = _object.AddComponent<LocalizedLabel>();
            Call("Reset");
            Call("OnEnable");
            label.Key = new LocalizationKey("menu.play");
            Assert.That(text.text, Is.EqualTo("PLAY"));

            container.Resolve<ILocalization>().SetLanguage("tr");
            Assert.That(text.text, Is.EqualTo("OYNA"));
        }

        // Edit mode does not call a component's own methods.
        private void Call(string method) =>
            typeof(LocalizedLabel).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_object.GetComponent<LocalizedLabel>(), null);
    }
}
