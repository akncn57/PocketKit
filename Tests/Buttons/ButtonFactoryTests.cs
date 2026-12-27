using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PocketKit.Buttons;
using PocketKit.Buttons.DI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using Object = UnityEngine.Object;

namespace PocketKit.Tests
{
    public sealed class ButtonFactoryTests
    {
        private GameObject _root;
        private ButtonFactory _buttons;
        private Texture2D _texture;
        private Sprite _sprite;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root", typeof(RectTransform), typeof(Canvas));
            _buttons = new ButtonFactory();
            _texture = new Texture2D(4, 4);
            _sprite = Sprite.Create(_texture, new Rect(0f, 0f, 4f, 4f), Vector2.zero);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_sprite);
            Object.DestroyImmediate(_texture);
        }

        [Test]
        public void APlainButton_HasWhatWasChosen()
        {
            var button = Create().Text("Play").Size(520f, 140f).Color(Color.green).TextColor(Color.red).FontSize(50f)
                .Sprite(_sprite).Icon(_sprite).Animation(ButtonAnimation.Bounce).Cooldown(0.5f).Build();

            var image = (Image)button.Button.targetGraphic;
            Assert.That(button.transform.parent, Is.EqualTo(_root.transform));
            Assert.That(((RectTransform)button.transform).rect.size, Is.EqualTo(new Vector2(520f, 140f)));
            Assert.That(button.Label.text, Is.EqualTo("Play"));
            Assert.That(button.Label.color, Is.EqualTo(Color.red));
            Assert.That(button.Label.fontSizeMax, Is.EqualTo(50f));
            Assert.That(image.color, Is.EqualTo(Color.green));
            Assert.That(image.sprite, Is.EqualTo(_sprite));
            Assert.That(button.Icon.sprite, Is.EqualTo(_sprite));
            Assert.That(button.Animation, Is.EqualTo(ButtonAnimation.Bounce));
            Assert.That(button.Cooldown, Is.EqualTo(0.5f));
        }

        [Test]
        public void TextAndIcon_DoNotOverlap()
        {
            var button = Create().Text("Play").Icon(_sprite).Size(400f, 100f).Build();

            var icon = button.Icon.rectTransform;
            var iconRight = icon.anchoredPosition.x + icon.rect.width;
            Assert.That(button.Label.rectTransform.offsetMin.x, Is.GreaterThanOrEqualTo(iconRight));
        }

        [Test]
        public void SetText_WorksOnAButtonThatStartedWithoutOne()
        {
            var button = Create().Build();

            button.SetText("Continue");

            Assert.That(button.Label.text, Is.EqualTo("Continue"));
        }

        [Test]
        public void AClick_ReachesTheFactoryFirstAndThenEachListener()
        {
            var heard = new List<string>();
            _buttons.Clicked += _ => heard.Add("any");
            var button = Create().OnClick(() => heard.Add("first")).OnClick(() => heard.Add("second")).Build();

            Click(button);

            Assert.That(heard, Is.EqualTo(new[] { "any", "first", "second" }));
        }

        [Test]
        public void AListenerThatThrows_DoesNotStopTheOthers()
        {
            var clicks = 0;
            _buttons.Clicked += _ => throw new InvalidOperationException("sound");
            var button = Create().OnClick(() => throw new InvalidOperationException("first")).OnClick(() => clicks++).Build();

            LogAssert.Expect(LogType.Exception, "InvalidOperationException: sound");
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: first");
            Click(button);

            Assert.That(clicks, Is.EqualTo(1));
        }

        [Test]
        public void ADoubleTap_CountsOnce()
        {
            var clicks = 0;
            var button = Create().Cooldown(10f).OnClick(() => clicks++).Build();

            Click(button);
            Click(button);

            Assert.That(clicks, Is.EqualTo(1));
        }

        [Test]
        public void WithoutACooldown_EveryTapCounts()
        {
            var clicks = 0;
            var button = Create().Cooldown(0f).OnClick(() => clicks++).Build();

            Click(button);
            Click(button);

            Assert.That(clicks, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator AfterTheCooldown_ATapCountsAgain()
        {
            var clicks = 0;
            var button = Create().Cooldown(0.05f).OnClick(() => clicks++).Build();
            Click(button);

            var end = Time.realtimeSinceStartup + 0.1f;
            while (Time.realtimeSinceStartup < end)
                yield return null;

            Click(button);

            Assert.That(clicks, Is.EqualTo(2));
        }

        [Test]
        public void AGreyButton_DoesNotClick()
        {
            var clicks = 0;
            var button = Create().OnClick(() => clicks++).Build();
            button.Interactable = false;

            Click(button);

            Assert.That(clicks, Is.Zero);
        }

        [Test]
        public void APrefab_KeepsWhatWasNotChosen()
        {
            var prefab = Prefab();
            prefab.GetComponent<Image>().color = Color.blue;
            prefab.GetComponentInChildren<TMP_Text>().color = Color.yellow;

            var button = new ButtonFactory(prefab).Create(_root.transform).Text("Play").Build();

            Assert.That(button.Button, Is.Not.EqualTo(prefab));
            Assert.That(button.gameObject.activeSelf, Is.True);
            Assert.That(button.Label.text, Is.EqualTo("Play"));
            Assert.That(button.Label.color, Is.EqualTo(Color.yellow));
            Assert.That(((Image)button.Button.targetGraphic).color, Is.EqualTo(Color.blue));
            Assert.That(((RectTransform)button.transform).rect.size, Is.EqualTo(new Vector2(200f, 80f)));
        }

        [Test]
        public void AnIconForAPrefabWithoutOne_IsAWarning()
        {
            LogAssert.Expect(LogType.Warning, "Button 'Prefab' has no icon to change.");

            Create().Prefab(Prefab()).Icon(_sprite).Build();
        }

        [Test]
        public void BuildingTwice_MakesTwoButtons()
        {
            var clicks = 0;
            var builder = Create().OnClick(() => clicks++);
            var first = builder.Build();
            var second = builder.Build();

            Click(first);
            Click(second);

            Assert.That(first, Is.Not.EqualTo(second));
            Assert.That(clicks, Is.EqualTo(2));
        }

        [Test]
        public void RegisterButtons_ResolvesOneSharedFactory()
        {
            var builder = new ContainerBuilder();
            builder.RegisterButtons();

            using var container = builder.Build();

            Assert.That(container.Resolve<ButtonFactory>(), Is.SameAs(container.Resolve<ButtonFactory>()));
        }

        private ButtonBuilder Create() => _buttons.Create(_root.transform);

        private Button Prefab()
        {
            var prefab = new GameObject("Prefab", typeof(RectTransform), typeof(Image), typeof(Button));
            prefab.transform.SetParent(_root.transform, false);
            prefab.SetActive(false);
            ((RectTransform)prefab.transform).sizeDelta = new Vector2(200f, 80f);
            var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(prefab.transform, false);
            var button = prefab.GetComponent<Button>();
            button.targetGraphic = prefab.GetComponent<Image>();
            return button;
        }

        // The way Unity clicks, so a grey button is asked too.
        private static void Click(PocketButton button) =>
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(null), ExecuteEvents.pointerClickHandler);
    }
}
