using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Styled uGUI HUD for the tavern shift: the XP / tavern level bar at the top, coins, spawn
/// status, controls, carried drink, the context-sensitive interaction prompt, level-up banner
/// and toast notifications.
/// Built entirely from code with a generated rounded-rect sprite so the scene stays light.
/// </summary>
public sealed class CatMafiaHud : MonoBehaviour
{
    static CatMafiaHud instance;
    static Sprite roundedSprite;
    static Sprite circleSprite;

    public static void Notify(string message, Color color)
    {
        if (instance) instance.ShowToast(message, color);
    }

    static readonly Color PanelColor = new Color(.065f, .04f, .055f, .86f);
    static readonly Color Gold = new Color(1f, .82f, .45f, 1f);
    static readonly Color WarmWhite = new Color(1f, .95f, .86f, 1f);
    static readonly Color WarmGray = new Color(.88f, .78f, .68f, .88f);
    static readonly Color Good = new Color(.58f, .95f, .64f, 1f);
    static readonly Color Bad = new Color(1f, .5f, .42f, 1f);

    Canvas canvas;
    Font font;

    Text coinText;
    Text statusText;
    RectTransform coinIcon;
    Image coinDisc;
    float shownCoinPunch;

    Text promptText;
    CanvasGroup promptGroup;
    RectTransform promptBorder;
    RectTransform promptPanel;
    float promptAlpha;

    Image carriedChip;
    Text carriedText;
    Text carriedInfo;

    RectTransform toastRoot;
    readonly List<Toast> toasts = new List<Toast>();

    // XP / level bar
    const float XpFillWidth = 538f;
    RectTransform xpBar;
    RectTransform xpFill;
    Image xpFillImage;
    RectTransform levelBadge;
    Text levelBadgeText;
    Text xpValueText;
    float shownXpProgress;
    float xpFlash;
    float levelPulse;
    int shownLevel = -1;
    int shownXpInLevel = -1;
    int shownXpForNext = -1;
    int lastLevelUpCount;

    // Level-up banner
    RectTransform levelBanner;
    CanvasGroup levelBannerGroup;
    Text levelBannerText;
    float levelBannerTimer;

    // Store UI
    RectTransform storeToggle;
    RectTransform storePanel;
    RectTransform[] storeRowRects = new RectTransform[0];
    Text[] storeRowNames = new Text[0];
    Text[] storeRowDescs = new Text[0];
    Text[] storeRowStatus = new Text[0];
    Text storeHeaderText;
    Text storeToggleText;
    bool storeOpen;
    bool shownStoreOpen;

    CatMafiaBarManager manager;
    CatMafiaDrinkCarrier carrier;
    CatMafiaInteractor interactor;
    string lastHudMessage = "";
    int shownCoins = -1;
    float refreshTimer;

    sealed class Toast
    {
        public RectTransform rect;
        public CanvasGroup group;
        public float age;
        public float life;
    }

    void Awake()
    {
        instance = this;
        Build();
    }

    void Start()
    {
        Resolve();
        lastHudMessage = CatMafiaBarManager.HudMessage;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Resolve()
    {
        if (!manager) manager = FindAnyObjectByType<CatMafiaBarManager>();
        if (!carrier) carrier = FindAnyObjectByType<CatMafiaDrinkCarrier>();
        if (!interactor) interactor = FindAnyObjectByType<CatMafiaInteractor>();
    }

    // ------------------------------------------------------------------ build

    void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        roundedSprite = MakeRoundedSprite(48, 14f, 3f);
        circleSprite = MakeCircleSprite(64);

        var canvasGo = new GameObject("HUD Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;

        BuildXpBar(canvasGo.transform);
        BuildCoinPanel(canvasGo.transform);
        BuildControlsPanel(canvasGo.transform);
        BuildPrompt(canvasGo.transform);
        BuildCarriedChip(canvasGo.transform);
        BuildStore(canvasGo.transform);

        var toastGo = new GameObject("Toasts", typeof(RectTransform));
        toastGo.transform.SetParent(canvasGo.transform, false);
        toastRoot = toastGo.GetComponent<RectTransform>();
        toastRoot.anchorMin = new Vector2(.5f, 1f);
        toastRoot.anchorMax = new Vector2(.5f, 1f);
        toastRoot.pivot = new Vector2(.5f, 1f);
        toastRoot.anchoredPosition = new Vector2(0f, -124f);
        toastRoot.sizeDelta = new Vector2(800f, 10f);

        BuildLevelBanner(canvasGo.transform);
    }

    void BuildXpBar(Transform parent)
    {
        var panel = MakeRounded(parent, "XP Panel", new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -22f), new Vector2(690f, 92f), new Color(.065f, .04f, .055f, .90f), roundedSprite);
        MakeRounded(panel, "XP Accent", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(.5f, 1f), new Vector2(0f, 0f), new Vector2(-26f, 4f), new Color(1f, .82f, .45f, .85f), roundedSprite);

        var badgeFrame = MakeRounded(panel, "Level Badge Frame", new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(18f, -3f), new Vector2(86f, 64f), new Color(1f, .82f, .45f, .95f), roundedSprite);
        levelBadge = badgeFrame;
        var badgeInner = MakeRounded(badgeFrame, "Level Badge", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(80f, 58f), new Color(.12f, .07f, .08f, 1f), roundedSprite);
        levelBadgeText = MakeText(badgeInner, "Level Text", "LV 1", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(80f, 44f), 25, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);

        MakeText(panel, "XP Title", "TAVERN LEVEL", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(118f, -11f), new Vector2(240f, 22f), 15, FontStyle.Bold, Gold, TextAnchor.UpperLeft);
        xpValueText = MakeText(panel, "XP Value", "0 / 100 XP", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -11f), new Vector2(320f, 22f), 16, FontStyle.Bold, WarmWhite, TextAnchor.UpperRight);

        xpBar = MakeRounded(panel, "XP Bar", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(118f, -37f), new Vector2(554f, 34f), new Color(.32f, .20f, .22f, 1f), roundedSprite);
        MakeRounded(xpBar, "XP Bar Inner", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(-6f, -6f), new Color(.05f, .03f, .04f, 1f), roundedSprite);
        xpFill = MakeRounded(xpBar, "XP Fill", new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(4f, 0f), new Vector2(0f, 24f), Gold, roundedSprite);
        xpFillImage = xpFill.GetComponent<Image>();
        MakeRounded(xpFill, "XP Fill Highlight", new Vector2(0f, .5f), new Vector2(1f, 1f), new Vector2(.5f, 1f), Vector2.zero, new Vector2(-6f, -5f), new Color(1f, 1f, 1f, .26f), roundedSprite);
        for (int i = 1; i < 4; i++)
        {
            float t = i / 4f;
            MakeRounded(xpBar, "XP Tick " + i, new Vector2(t, 0f), new Vector2(t, 1f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(2f, -10f), new Color(1f, 1f, 1f, .12f), roundedSprite);
        }
    }

    void BuildLevelBanner(Transform parent)
    {
        var outer = MakeRounded(parent, "Level Up Banner", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 150f), new Vector2(680f, 106f), new Color(1f, .82f, .45f, .96f), roundedSprite);
        var inner = MakeRounded(outer, "Level Up Inner", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(672f, 98f), new Color(.075f, .045f, .055f, .97f), roundedSprite);
        levelBannerText = MakeText(inner, "Level Up Text", "LEVEL UP!", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(640f, 80f), 36, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);
        levelBannerGroup = outer.gameObject.AddComponent<CanvasGroup>();
        levelBannerGroup.alpha = 0f;
        levelBannerGroup.blocksRaycasts = false;
        levelBanner = outer;
    }

    void BuildCoinPanel(Transform parent)
    {
        var panel = MakeRounded(parent, "Coin Panel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -30f), new Vector2(420f, 156f), PanelColor, roundedSprite);
        MakeRounded(panel, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, .5f), new Vector2(0f, 0f), new Vector2(7f, -18f), Gold, roundedSprite);

        MakeText(panel, "Title", "CAT MAFIA TAVERN", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -16f), new Vector2(370f, 40f), 31, FontStyle.Bold, Gold, TextAnchor.UpperLeft);
        MakeText(panel, "Subtitle", "Night shift · serve drinks, collect tips, hear secrets", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(29f, -52f), new Vector2(380f, 26f), 17, FontStyle.Normal, WarmGray, TextAnchor.UpperLeft);

        var icon = new GameObject("Coin Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        icon.transform.SetParent(panel, false);
        coinIcon = icon.GetComponent<RectTransform>();
        coinIcon.anchorMin = coinIcon.anchorMax = coinIcon.pivot = new Vector2(0f, 1f);
        coinIcon.anchoredPosition = new Vector2(30f, -86f);
        coinIcon.sizeDelta = new Vector2(38f, 38f);
        coinDisc = icon.GetComponent<Image>();
        coinDisc.sprite = circleSprite;
        coinDisc.color = Gold;

        coinText = MakeText(panel, "Coins", "0", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -78f), new Vector2(160f, 56f), 46, FontStyle.Bold, WarmWhite, TextAnchor.MiddleLeft);
        MakeText(panel, "Coins Label", "COINS", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(212f, -96f), new Vector2(120f, 24f), 18, FontStyle.Bold, Gold, TextAnchor.MiddleLeft);
        statusText = MakeText(panel, "Status", "", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(29f, -124f), new Vector2(380f, 24f), 17, FontStyle.Italic, WarmGray, TextAnchor.MiddleLeft);
    }

    void BuildControlsPanel(Transform parent)
    {
        var panel = MakeRounded(parent, "Controls Panel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -30f), new Vector2(520f, 186f), new Color(.065f, .04f, .055f, .72f), roundedSprite);
        MakeText(panel, "Controls Title", "HOW TO PLAY", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -12f), new Vector2(300f, 24f), 17, FontStyle.Bold, Gold, TextAnchor.UpperLeft);
        MakeText(panel, "Controls 1", "WASD  move     Shift  sprint     Space  jump", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -42f), new Vector2(480f, 24f), 18, FontStyle.Normal, WarmWhite, TextAnchor.UpperLeft);
        MakeText(panel, "Controls 2", "E  take drink / serve     Q  drop drink", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -68f), new Vector2(480f, 24f), 18, FontStyle.Normal, WarmWhite, TextAnchor.UpperLeft);
        MakeText(panel, "Controls 3", "RMB drag  orbit     Wheel  zoom     Click tipsy mafia  eavesdrop", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -94f), new Vector2(480f, 24f), 18, FontStyle.Normal, WarmWhite, TextAnchor.UpperLeft);
        MakeText(panel, "Controls 4", "B  tavern store (Level 4+)     1-4  buy upgrade", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -120f), new Vector2(480f, 24f), 18, FontStyle.Bold, Gold, TextAnchor.UpperLeft);
        MakeText(panel, "Controls 5", "F  at the back door     leave the tavern", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -146f), new Vector2(480f, 24f), 18, FontStyle.Normal, WarmWhite, TextAnchor.UpperLeft);
    }

    void BuildPrompt(Transform parent)
    {
        var border = MakeRounded(parent, "Prompt Border", new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 62f), new Vector2(680f, 82f), new Color(1f, .8f, .42f, .85f), roundedSprite);
        promptBorder = border;
        var panel = MakeRounded(border, "Prompt Panel", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(674f, 76f), new Color(.06f, .038f, .05f, .94f), roundedSprite);
        promptPanel = panel;
        promptText = MakeText(panel, "Prompt Text", "", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(640f, 60f), 29, FontStyle.Bold, WarmWhite, TextAnchor.MiddleCenter);
        promptGroup = border.gameObject.AddComponent<CanvasGroup>();
        promptGroup.alpha = 0f;
        promptGroup.blocksRaycasts = false;
    }

    void BuildCarriedChip(Transform parent)
    {
        var panel = MakeRounded(parent, "Carried Panel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34f, 34f), new Vector2(390f, 78f), PanelColor, roundedSprite);
        var chip = MakeRounded(panel, "Drink Chip", new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(16f, 0f), new Vector2(46f, 46f), new Color(.35f, .3f, .3f, 1f), roundedSprite);
        carriedChip = chip.GetComponent<Image>();
        MakeText(panel, "Carried Label", "IN PAW", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(76f, -10f), new Vector2(160f, 20f), 15, FontStyle.Bold, Gold, TextAnchor.UpperLeft);
        carriedText = MakeText(panel, "Carried Name", "Empty paw", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(76f, 10f), new Vector2(210f, 34f), 26, FontStyle.Bold, WarmWhite, TextAnchor.LowerLeft);
        carriedInfo = MakeText(panel, "Carried Info", "grab a drink from the bar", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 14f), new Vector2(200f, 24f), 15, FontStyle.Normal, WarmGray, TextAnchor.LowerRight);
    }

    void BuildStore(Transform parent)
    {
        var toggle = MakeRounded(parent, "Store Toggle", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -198f), new Vector2(300f, 54f), new Color(1f, .82f, .45f, .95f), roundedSprite);
        storeToggle = toggle;
        var toggleInner = MakeRounded(toggle, "Store Toggle Inner", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(294f, 48f), new Color(.075f, .045f, .055f, .96f), roundedSprite);
        storeToggleText = MakeText(toggleInner, "Store Toggle Text", "TAVERN STORE  [B]", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(280f, 40f), 21, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);

        var panelBorder = MakeRounded(parent, "Store Panel Border", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -260f), new Vector2(552f, 478f), new Color(1f, .82f, .45f, .92f), roundedSprite);
        storePanel = panelBorder;
        var panel = MakeRounded(panelBorder, "Store Panel", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(546f, 472f), new Color(.065f, .04f, .055f, .97f), roundedSprite);
        MakeText(panel, "Store Title", "TAVERN STORE", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -14f), new Vector2(300f, 32f), 26, FontStyle.Bold, Gold, TextAnchor.UpperLeft);
        storeHeaderText = MakeText(panel, "Store Header", "", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -17f), new Vector2(330f, 26f), 16, FontStyle.Bold, WarmWhite, TextAnchor.UpperRight);

        storeRowRects = new RectTransform[CatMafiaStore.ItemCount];
        storeRowNames = new Text[CatMafiaStore.ItemCount];
        storeRowDescs = new Text[CatMafiaStore.ItemCount];
        storeRowStatus = new Text[CatMafiaStore.ItemCount];
        for (int i = 0; i < CatMafiaStore.ItemCount; i++)
        {
            var item = (CatMafiaStoreItem)i;
            var row = MakeRounded(panel, "Store Row " + (i + 1), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -58f - i * 100f), new Vector2(510f, 90f), new Color(.13f, .08f, .095f, .96f), roundedSprite);
            MakeRounded(row, "Row Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, .5f), new Vector2(0f, 0f), new Vector2(6f, -14f), Gold, roundedSprite);
            MakeText(row, "Key", (i + 1).ToString(), new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(16f, 0f), new Vector2(28f, 40f), 22, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);
            storeRowNames[i] = MakeText(row, "Name", CatMafiaStore.ItemName(item), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -8f), new Vector2(280f, 28f), 21, FontStyle.Bold, WarmWhite, TextAnchor.UpperLeft);
            storeRowDescs[i] = MakeText(row, "Desc", CatMafiaStore.ItemDescription(item), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -38f), new Vector2(300f, 44f), 14, FontStyle.Normal, WarmGray, TextAnchor.UpperLeft);
            storeRowStatus[i] = MakeText(row, "Status", "", new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-18f, 0f), new Vector2(160f, 64f), 18, FontStyle.Bold, Gold, TextAnchor.MiddleRight);
            storeRowRects[i] = row;
        }
        panelBorder.gameObject.SetActive(false);
        shownStoreOpen = false;
    }

    void HandleStoreInput()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.bKey.wasPressedThisFrame)
        {
            storeOpen = !storeOpen;
            if (storeOpen && !CatMafiaStore.StoreUnlocked)
                ShowToast("Tavern Store unlocks at Level 4 — keep serving drinks!", new Color(1f, .78f, .45f));
        }
        if (storeOpen && keyboard != null)
        {
            for (int i = 0; i < CatMafiaStore.ItemCount; i++)
            {
                Key key = i == 0 ? Key.Digit1 : i == 1 ? Key.Digit2 : i == 2 ? Key.Digit3 : Key.Digit4;
                if (keyboard[key].wasPressedThisFrame) TryBuyStoreItem(i);
            }
        }
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 screenPos = mouse.position.ReadValue();
            if (storeToggle && RectTransformUtility.RectangleContainsScreenPoint(storeToggle, screenPos, null))
                storeOpen = !storeOpen;
            else if (storeOpen)
            {
                for (int i = 0; i < storeRowRects.Length; i++)
                    if (storeRowRects[i] && RectTransformUtility.RectangleContainsScreenPoint(storeRowRects[i], screenPos, null))
                    {
                        TryBuyStoreItem(i);
                        break;
                    }
            }
        }
    }

    void TryBuyStoreItem(int index)
    {
        if (index < 0 || index >= CatMafiaStore.ItemCount) return;
        var item = (CatMafiaStoreItem)index;
        if (CatMafiaStore.TryBuy(item))
            ShowToast("Bought " + CatMafiaStore.ItemName(item) + " · -" + CatMafiaStore.Cost(item) + " coins", Gold);
    }

    void UpdateStoreUI(float dt)
    {
        if (storePanel && storeOpen != shownStoreOpen)
        {
            shownStoreOpen = storeOpen;
            storePanel.gameObject.SetActive(storeOpen);
        }
        if (storeToggleText && storeToggle)
        {
            bool unlocked = CatMafiaStore.StoreUnlocked;
            Color pulseColor = unlocked ? Color.Lerp(Gold, Color.white, .5f + .5f * Mathf.Sin(Time.unscaledTime * 3.2f)) : Gold;
            storeToggleText.color = storeOpen ? WarmWhite : pulseColor;
            storeToggle.localScale = Vector3.one * (storeOpen ? 1.03f : 1f);
        }
        if (!storeOpen) return;
        bool storeUnlocked = CatMafiaStore.StoreUnlocked;
        if (storeHeaderText)
            storeHeaderText.text = (storeUnlocked ? "Coins: " + CatMafiaBarManager.Money : "LOCKED · Reach Level " + CatMafiaStore.UnlockLevel) + "   [B] close";
        for (int i = 0; i < CatMafiaStore.ItemCount; i++)
        {
            var item = (CatMafiaStoreItem)i;
            if (storeRowNames.Length > i && storeRowNames[i])
            {
                int owned = CatMafiaStore.Owned(item);
                int max = CatMafiaStore.MaxCount(item);
                storeRowNames[i].text = max > 1 ? CatMafiaStore.ItemName(item) + "  (" + owned + "/" + max + ")" : CatMafiaStore.ItemName(item);
            }
            if (!storeRowStatus[i]) continue;
            int cost = CatMafiaStore.Cost(item);
            if (CatMafiaStore.IsSoldOut(item))
            {
                storeRowStatus[i].text = "OWNED";
                storeRowStatus[i].color = Good;
            }
            else if (!storeUnlocked)
            {
                storeRowStatus[i].text = "LOCKED\nLV " + CatMafiaStore.UnlockLevel + " · " + cost + "c";
                storeRowStatus[i].color = new Color(.75f, .68f, .62f, 1f);
            }
            else if (CatMafiaBarManager.Money < cost)
            {
                storeRowStatus[i].text = cost + "c\nNEED " + (cost - CatMafiaBarManager.Money) + " more";
                storeRowStatus[i].color = Bad;
            }
            else
            {
                storeRowStatus[i].text = "BUY\n" + cost + "c  [" + (i + 1) + "]";
                storeRowStatus[i].color = Gold;
            }
            if (storeRowRects[i])
                storeRowRects[i].GetComponent<Image>().color = CatMafiaStore.CanBuy(item, out _) ? new Color(.18f, .11f, .12f, .98f) : new Color(.13f, .08f, .095f, .92f);
        }
    }

    // ------------------------------------------------------------------ update

    void Update()
    {
        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f || !manager || !carrier || !interactor)
        {
            refreshTimer = 1.5f;
            Resolve();
        }
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        HandleStoreInput();
        UpdateStoreUI(dt);

        // Coins
        int coins = CatMafiaBarManager.Money;
        if (coins != shownCoins)
        {
            if (shownCoins >= 0 && coins > shownCoins) shownCoinPunch = 1f;
            shownCoins = coins;
            if (coinText) coinText.text = coins.ToString();
        }
        shownCoinPunch = Mathf.Max(0f, shownCoinPunch - dt * 2.6f);
        float punch = 1f + .32f * Mathf.Sin(shownCoinPunch * Mathf.PI);
        if (coinIcon) coinIcon.localScale = Vector3.one * punch;
        if (coinDisc) coinDisc.color = Color.Lerp(Gold, Color.white, shownCoinPunch);
        if (coinText) coinText.color = Color.Lerp(WarmWhite, Gold, shownCoinPunch);

        // XP bar / tavern level
        int level = CatMafiaBarManager.Level;
        int xpInLevel = CatMafiaBarManager.XpInLevel;
        int xpForNext = CatMafiaBarManager.XpForNextLevel;
        bool leveledUp = shownLevel != level;
        if (leveledUp)
        {
            if (shownLevel >= 0)
            {
                levelPulse = 1f;
                shownXpProgress = 0f;
                if (level >= CatMafiaStore.UnlockLevel && shownLevel < CatMafiaStore.UnlockLevel)
                    ShowToast("Tavern Store unlocked! Press B to spend your coins on upgrades.", Gold);
            }
            shownLevel = level;
            if (levelBadgeText) levelBadgeText.text = "LV " + level;
        }
        if (shownXpInLevel != xpInLevel || shownXpForNext != xpForNext)
        {
            if (shownXpInLevel >= 0 && xpInLevel > shownXpInLevel && xpForNext == shownXpForNext) xpFlash = 1f;
            shownXpInLevel = xpInLevel;
            shownXpForNext = xpForNext;
            if (xpValueText) xpValueText.text = xpInLevel + " / " + xpForNext + " XP";
        }
        float targetProgress = xpForNext > 0 ? Mathf.Clamp01((float)xpInLevel / xpForNext) : 0f;
        if (leveledUp) shownXpProgress = 0f;
        else shownXpProgress = Mathf.Lerp(shownXpProgress, targetProgress, 1f - Mathf.Exp(-9f * dt));
        if (xpFill)
        {
            xpFill.sizeDelta = new Vector2(XpFillWidth * shownXpProgress, 24f);
            xpFill.gameObject.SetActive(shownXpProgress > .001f);
        }
        xpFlash = Mathf.Max(0f, xpFlash - dt * 2.8f);
        levelPulse = Mathf.Max(0f, levelPulse - dt * 1.6f);
        if (xpFillImage) xpFillImage.color = Color.Lerp(Gold, Color.white, Mathf.Max(xpFlash, levelPulse * .6f));
        if (xpBar) xpBar.localScale = Vector3.one * (1f + .04f * Mathf.Sin(xpFlash * Mathf.PI) + .05f * Mathf.Sin(levelPulse * Mathf.PI));
        if (levelBadge) levelBadge.localScale = Vector3.one * (1f + .28f * Mathf.Sin(levelPulse * Mathf.PI));

        int levelUps = CatMafiaBarManager.LevelUpCount;
        if (levelUps != lastLevelUpCount)
        {
            if (levelUps > lastLevelUpCount)
            {
                levelBannerTimer = 2.9f;
                if (levelBannerText) levelBannerText.text = "LEVEL UP!  ·  TAVERN LEVEL " + level;
                string levelMessage = CatMafiaBarManager.LevelUpMessage;
                if (!string.IsNullOrEmpty(levelMessage)) ShowToast(levelMessage, Gold);
            }
            lastLevelUpCount = levelUps;
        }
        if (levelBannerGroup)
        {
            if (levelBannerTimer > 0f)
            {
                levelBannerTimer -= dt;
                float age = 2.9f - levelBannerTimer;
                float appear = Mathf.Clamp01(age / .28f);
                float fade = Mathf.Clamp01(levelBannerTimer / .5f);
                levelBannerGroup.alpha = Mathf.Min(appear, fade);
                float pop = 1f + .12f * Mathf.Sin(Mathf.Clamp01(age / .45f) * Mathf.PI);
                if (levelBanner)
                {
                    levelBanner.localScale = Vector3.one * (Mathf.Lerp(.82f, 1f, Mathf.SmoothStep(0f, 1f, appear)) * pop);
                    levelBanner.anchoredPosition = new Vector2(0f, 150f + (1f - Mathf.SmoothStep(0f, 1f, appear)) * 26f);
                }
            }
            else levelBannerGroup.alpha = 0f;
        }

        // Spawn status
        if (statusText && manager)
        {
            string status = manager.SpawnStatus;
            if (statusText.text != status) statusText.text = status;
        }

        // Bar manager message -> toast
        string msg = CatMafiaBarManager.HudMessage;
        if (msg != lastHudMessage)
        {
            lastHudMessage = msg;
            if (!string.IsNullOrEmpty(msg)) ShowToast(msg, ColorForMessage(msg));
        }

        // Prompt
        string prompt = interactor ? interactor.CurrentPrompt : "";
        if (promptText && promptText.text != prompt)
        {
            promptText.text = prompt;
            float width = Mathf.Clamp(promptText.preferredWidth + 96f, 320f, 1120f);
            if (promptPanel) promptPanel.sizeDelta = new Vector2(width - 6f, 76f);
            if (promptBorder) promptBorder.sizeDelta = new Vector2(width, 82f);
        }
        promptAlpha = Mathf.MoveTowards(promptAlpha, string.IsNullOrEmpty(prompt) ? 0f : 1f, dt * 7f);
        if (promptGroup) promptGroup.alpha = promptAlpha;

        // Carried drink
        bool hasDrink = carrier && carrier.HasDrink;
        if (carriedText)
        {
            string name = hasDrink ? CatMafiaDrinks.DisplayName(carrier.CarriedDrink) : "Empty paw";
            if (carriedText.text != name) carriedText.text = name;
            if (carriedChip)
            {
                Color target = hasDrink ? CatMafiaDrinks.Accent(carrier.CarriedDrink) : new Color(.35f, .3f, .3f, 1f);
                carriedChip.color = Color.Lerp(carriedChip.color, target, 1f - Mathf.Exp(-12f * dt));
            }
            if (carriedInfo)
            {
                string info = hasDrink
                    ? "+" + CatMafiaDrinks.StrengthPercent(carrier.CarriedDrink) + "% · +" + CatMafiaDrinks.Tip(carrier.CarriedDrink) + "c"
                    : "grab a drink from the bar";
                if (carriedInfo.text != info) carriedInfo.text = info;
            }
        }

        UpdateToasts(dt);
    }

    static Color ColorForMessage(string message)
    {
        if (message.IndexOf("Secret", System.StringComparison.OrdinalIgnoreCase) >= 0) return Gold;
        if (message.IndexOf("Served", System.StringComparison.OrdinalIgnoreCase) >= 0) return Good;
        if (message.IndexOf("LEVEL UP", System.StringComparison.OrdinalIgnoreCase) >= 0) return Gold;
        if (message.IndexOf("No ", System.StringComparison.OrdinalIgnoreCase) == 0) return Bad;
        return WarmWhite;
    }

    // ------------------------------------------------------------------ toasts

    void ShowToast(string message, Color accent)
    {
        if (!toastRoot || string.IsNullOrEmpty(message)) return;
        if (toasts.Count >= 4)
        {
            var oldest = toasts[0];
            toasts.RemoveAt(0);
            if (oldest.rect) Destroy(oldest.rect.gameObject);
        }
        var panel = MakeRounded(toastRoot, "Toast", new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(.5f, 1f), Vector2.zero, new Vector2(600f, 54f), new Color(.06f, .038f, .05f, .93f), roundedSprite);
        MakeRounded(panel, "Toast Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, .5f), new Vector2(0f, 0f), new Vector2(6f, -12f), accent, roundedSprite);
        var text = MakeText(panel, "Toast Text", message, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(6f, 0f), new Vector2(560f, 44f), 23, FontStyle.Bold, WarmWhite, TextAnchor.MiddleCenter);
        float width = Mathf.Clamp(text.preferredWidth + 74f, 300f, 860f);
        panel.sizeDelta = new Vector2(width, 54f);
        var group = panel.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        toasts.Add(new Toast { rect = panel, group = group, age = 0f, life = 2.7f });
    }

    void UpdateToasts(float dt)
    {
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            var toast = toasts[i];
            toast.age += dt;
            if (toast.age >= toast.life || !toast.rect)
            {
                if (toast.rect) Destroy(toast.rect.gameObject);
                toasts.RemoveAt(i);
                continue;
            }
            float appear = Mathf.Clamp01(toast.age / .22f);
            float fade = Mathf.Clamp01((toast.life - toast.age) / .45f);
            toast.group.alpha = Mathf.Min(appear, fade);
            float y = -i * 64f + (1f - Mathf.SmoothStep(0f, 1f, appear)) * -18f;
            toast.rect.anchoredPosition = new Vector2(0f, y);
        }
    }

    // ------------------------------------------------------------------ helpers

    static RectTransform MakeRounded(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    Text MakeText(Transform parent, string name, string value, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color color, TextAnchor alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        var text = go.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.supportRichText = false;
        return text;
    }

    static Sprite MakeRoundedSprite(int size, float radius, float border)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "HUD Rounded Rect";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        float half = size * .5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + .5f - half);
                float py = Mathf.Abs(y + .5f - half);
                float qx = px - (half - radius);
                float qy = py - (half - radius);
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                float d = outside + inside - radius;
                float a = Mathf.Clamp01(.5f - d);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        int b = Mathf.CeilToInt(border);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    static Sprite MakeCircleSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "HUD Circle";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];
        float half = size * .5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(half, half));
                float a = Mathf.Clamp01(half - d + .5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
    }
}
