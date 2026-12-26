using System;
using System.Collections.Generic;
using LitMotion;
using PocketKit.Events;
using PocketKit.Localization;
using PocketKit.Popup;
using PocketKit.RecyclingList;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketKit.Demo
{
    public readonly struct CoinsChangedEvent : IGameEvent
    {
        public readonly int Coins;
        public CoinsChangedEvent(int coins) => Coins = coins;
    }

    /// <summary>
    /// One screen that uses five modules: a recycling list of 1,000 players, stacked popups, four languages, and events
    /// between them. Open the Demo scene and press Play, or put this on an empty object. Best in a portrait Game view.
    /// </summary>
    public sealed class PocketKitDemo : MonoBehaviour, IRecyclingListSource
    {
        private const int Players = 1000;
        private const int Gift = 250;

        private readonly EventBus _events = new EventBus(Debug.LogException);
        private readonly List<Image> _languageButtons = new List<Image>();

        private LocalizationService _localization;
        private PopupSystem _popups;
        private RecyclingListView _list;
        private PopupData _rewardData;
        private PopupData _greatData;
        private IDisposable _subscription;
        private TMP_Text _title;
        private TMP_Text _subtitle;
        private TMP_Text _coinsLabel;
        private TMP_Text _rewardLabel;
        private int _coins = 1000;
        private int _shownCells = -1;
        private bool _claimed;

        int IRecyclingListSource.Count => Players;
        int IRecyclingListSource.TypeOf(int index) => 0;
        float IRecyclingListSource.SizeOf(int index) => 0f;

        void IRecyclingListSource.Bind(RectTransform cell, int index)
        {
            var wins = Mathf.Max(1, (Players - index) / 7);
            var score = (Players - index) * 137;

            cell.GetComponent<LeaderboardRow>().Show(
                index + 1,
                _localization.Format(DemoTexts.Player, index + 1),
                _localization.Format(DemoTexts.Wins, wins),
                _localization.Fill("{0:N0}", score));
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            _localization = new LocalizationService(new DemoTexts(), DeviceLanguage.Code);

            var canvas = CreateCanvas();
            CreateHeader(canvas);
            CreateList(canvas);
            CreateRewardButton(canvas);
            CreatePopups(canvas);

            _localization.Changed += WriteTexts;
            _subscription = _events.Subscribe<CoinsChangedEvent>(changed => WriteCoins(changed.Coins));

            _list.SetSource(this);
            WriteTexts();
        }

        private void OnDestroy()
        {
            _localization.Changed -= WriteTexts;
            _subscription.Dispose();
            Destroy(_rewardData);
            Destroy(_greatData);
        }

        private void Update()
        {
            if (BackPressed())
                _popups.HandleBack();

            WriteCells();
        }

        private void OpenReward()
        {
            var popup = _popups.Open<MessagePopup>(_rewardData);
            ShowReward(popup);
        }

        private void ShowReward(MessagePopup popup)
        {
            var body = _claimed ? _localization.Get(DemoTexts.Claimed) : _localization.Get(DemoTexts.RewardBody) + "\n<size=140%>+" + Gift;
            var button = _claimed ? DemoTexts.Ok : DemoTexts.Claim;
            popup.Show(_localization.Get(DemoTexts.Reward), body, _localization.Get(button), () => Claim(popup));
        }

        private void Claim(MessagePopup reward)
        {
            if (_claimed)
            {
                _popups.Close(reward);
                return;
            }

            _claimed = true;
            _coins += Gift;
            _events.Publish(new CoinsChangedEvent(_coins));

            // On top of the first one, which hides and comes back when this closes.
            var great = _popups.Open<MessagePopup>(_greatData);
            great.Show(_localization.Get(DemoTexts.Great), _localization.Format(DemoTexts.GreatBody, _coins),
                _localization.Get(DemoTexts.Ok), () => _popups.Close(great));
            ShowReward(reward);
        }

        private void WriteTexts()
        {
            _title.text = _localization.Get(DemoTexts.Title);
            _rewardLabel.text = _localization.Get(DemoTexts.Reward);
            _shownCells = -1;
            WriteCells();
            WriteCoins(_coins);
            _list.Refresh();

            for (var i = 0; i < _languageButtons.Count; i++)
                _languageButtons[i].color = _localization.Languages[i].Code == _localization.Language ? DemoUi.Yellow : DemoUi.Soft;
        }

        private void WriteCoins(int coins) => _coinsLabel.text = _localization.Fill("{0:N0}", coins);

        private void WriteCells()
        {
            if (_shownCells == _list.VisibleCells.Count)
                return;

            _shownCells = _list.VisibleCells.Count;
            _subtitle.text = _localization.Format(DemoTexts.Cells, Players, _shownCells);
        }

        private void CreateHeader(RectTransform canvas)
        {
            _title = DemoUi.Rect("Title", canvas, new Vector2(660f, 110f)).At(0f, 1f, 60f, -70f)
                .Label(88f, Color.white, TextAlignmentOptions.Left);
            _subtitle = DemoUi.Rect("Subtitle", canvas, new Vector2(660f, 56f)).At(0f, 1f, 60f, -180f)
                .Label(38f, DemoUi.Soft, TextAlignmentOptions.Left);

            var coins = DemoUi.Rect("Coins", canvas, new Vector2(270f, 96f)).At(1f, 1f, -60f, -86f);
            coins.Box(DemoUi.Panel, 48f);
            DemoUi.Rect("Coin", coins, new Vector2(60f, 60f)).At(0f, 0.5f, 20f, 0f).Box(DemoUi.Yellow, 30f);
            _coinsLabel = DemoUi.Rect("Label", coins, Vector2.zero).Fill(92f, 10f, 24f, 10f).Label(46f, Color.white);

            for (var i = 0; i < _localization.Languages.Count; i++)
            {
                var language = _localization.Languages[i];
                var button = DemoUi.Button("Language " + language.Code, canvas, new Vector2(228f, 84f), DemoUi.Soft, 42f, out var label);
                ((RectTransform)button.transform).At(0f, 1f, 60f + i * 244f, -270f);
                button.onClick.AddListener(() => _localization.SetLanguage(language.Code));
                label.text = language.Name;
                _languageButtons.Add((Image)button.targetGraphic);
            }
        }

        private void CreateList(RectTransform canvas)
        {
            var area = DemoUi.Rect("List", canvas, Vector2.zero).Fill(0f, 250f, 0f, 390f);
            var viewport = DemoUi.Rect("Viewport", area, Vector2.zero).Fill();
            viewport.gameObject.AddComponent<RectMask2D>();

            // Catches drags between the rows.
            viewport.gameObject.AddComponent<Image>().color = Color.clear;

            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = DemoUi.Rect("Content", viewport, Vector2.zero);
            scroll.horizontal = false;

            _list = area.gameObject.AddComponent<RecyclingListView>();
            _list.Spacing = 18f;
            _list.SetTemplates(LeaderboardRow.CreateTemplate(Templates(canvas)));
        }

        private void CreateRewardButton(RectTransform canvas)
        {
            var button = DemoUi.Button("Reward", canvas, new Vector2(960f, 150f), DemoUi.Yellow, 60f, out _rewardLabel);
            ((RectTransform)button.transform).At(0.5f, 0f, 0f, 60f);
            button.onClick.AddListener(OpenReward);
        }

        private void CreatePopups(RectTransform canvas)
        {
            var layer = DemoUi.Rect("Popups", canvas, Vector2.zero).Fill();
            _popups = layer.gameObject.AddComponent<PopupSystem>();

            var templates = Templates(canvas);
            _rewardData = PopupData.Create(
                MessagePopup.CreateTemplate("Reward Popup", templates, DemoUi.Yellow),
                new PopupAnimationData { Type = PopupAnimationType.Scale, Duration = 0.35f, Ease = Ease.OutBack },
                new PopupAnimationData { Type = PopupAnimationType.Scale, Duration = 0.2f, Ease = Ease.InBack });
            _greatData = PopupData.Create(
                MessagePopup.CreateTemplate("Great Popup", templates, DemoUi.Coral),
                new PopupAnimationData { Type = PopupAnimationType.SlideFromBottom, Duration = 0.4f, Ease = Ease.OutBack, Magnitude = 1600f },
                new PopupAnimationData { Type = PopupAnimationType.SlideFromBottom, Duration = 0.25f, Ease = Ease.InQuad, Magnitude = 1600f });
        }

        // An inactive parent: what is under it never wakes up, like a prefab.
        private static Transform Templates(RectTransform canvas)
        {
            var templates = DemoUi.Rect("Templates", canvas, Vector2.zero);
            templates.gameObject.SetActive(false);
            return templates;
        }

        private RectTransform CreateCanvas()
        {
            var view = Camera.main;

            if (view == null)
                view = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();

            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = DemoUi.Navy;

            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = view;
            canvas.planeDistance = 10f;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 |
                AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = Screen.width > Screen.height ? 1f : 0f;

            if (EventSystem.current == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem));
#if POCKETKIT_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
                events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                events.AddComponent<StandaloneInputModule>();
#endif
            }

            return (RectTransform)canvas.transform;
        }

        // Android's back button is the Escape key in Unity.
        private static bool BackPressed()
        {
#if POCKETKIT_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
