using UnityEngine;

/// <summary>
/// Owns the living tavern environment. Two things change the place visually and functionally:
///   • Tavern level-ups enlarge the bar counter, add gold trim / candles / pendant lamps / the
///     grand tavern sign and make the room feel richer as the player levels up.
///   • Store purchases (Level 4+) activate extra round tables with stools, the extended bar with
///     extra bar stools, a crystal chandelier with red carpet, and the premium drink stations.
/// The scene objects are pre-built by the editor setup and toggled here at runtime.
/// </summary>
public sealed class CatMafiaTavernUpgrades : MonoBehaviour
{
    [Header("Scene references (assigned by CatMafiaGameplaySetup)")]
    [SerializeField] Transform barCounter;
    [SerializeField] Transform barTrim;
    [SerializeField] Transform[] levelGroups = new Transform[0];
    [SerializeField] GameObject[] tableUpgrades = new GameObject[0];
    [SerializeField] GameObject barUpgrade;
    [SerializeField] Transform[] barExtensionSegments = new Transform[0];
    [SerializeField] Transform[] barExtensionStools = new Transform[0];
    [SerializeField] GameObject chandelierUpgrade;
    [SerializeField] GameObject premiumUpgrade;

    [Header("Bar growth")]
    [SerializeField] float growthPerLevel = .05f;
    [SerializeField] float maxGrowth = .25f;

    public float CurrentGrowth => growth;
    public int ActiveLevelTiers { get; private set; }
    public bool BarUpgradeActive => barUpgrade && barUpgrade.activeSelf;
    public bool ChandelierActive => chandelierUpgrade && chandelierUpgrade.activeSelf;
    public bool PremiumActive => premiumUpgrade && premiumUpgrade.activeSelf;
    public int ActiveTableUpgrades { get; private set; }

    CatMafiaBarManager manager;
    Vector3 baseScale;
    Vector3 baseWorldPos;
    float baseFrontZ;
    float baseWidth;
    float growth = 1f;
    float shownGrowth = -1f;
    int shownLevel = -1;
    int shownTables = -1;
    int shownBar = -1;
    bool shownChandelier;
    bool shownPremium;
    bool resolved;

    void Start()
    {
        Resolve();
    }

    void Resolve()
    {
        if (resolved) return;
        resolved = true;
        manager = FindAnyObjectByType<CatMafiaBarManager>();
        if (!barCounter) return;
        baseScale = barCounter.localScale;
        baseWorldPos = barCounter.position;
        var renderers = barCounter.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            baseFrontZ = bounds.min.z;
            baseWidth = Mathf.Max(1f, bounds.size.x);
        }
        else
        {
            baseFrontZ = baseWorldPos.z - 1f;
            baseWidth = 11f;
        }
        growth = TargetGrowth(CatMafiaBarManager.Level);
        ApplyGrowth(true);
        ApplyLevel(CatMafiaBarManager.Level);
        SyncTables();
        SyncBar();
        SyncDecor();
    }

    void Update()
    {
        if (!resolved) Resolve();
        ApplyLevel(CatMafiaBarManager.Level);
        SyncTables();
        SyncBar();
        SyncDecor();

        float target = TargetGrowth(CatMafiaBarManager.Level);
        if (Mathf.Abs(growth - target) > .0001f)
        {
            growth = Mathf.MoveTowards(growth, target, Time.unscaledDeltaTime * .55f);
            ApplyGrowth(false);
        }
    }

    float TargetGrowth(int level)
    {
        return 1f + Mathf.Min(maxGrowth, Mathf.Max(0, level - 1) * growthPerLevel);
    }

    void ApplyGrowth(bool force)
    {
        if (!barCounter) return;
        if (!force && Mathf.Abs(growth - shownGrowth) < .0004f) return;
        shownGrowth = growth;

        // Grow the bar counter around its front edge so the customer side stays put.
        barCounter.localScale = new Vector3(baseScale.x * growth, baseScale.y, baseScale.z * growth);
        barCounter.position = new Vector3(baseWorldPos.x, baseWorldPos.y, baseFrontZ - (baseFrontZ - baseWorldPos.z) * growth);

        float halfWidth = baseWidth * .5f * growth;
        if (barTrim)
        {
            Vector3 s = barTrim.localScale;
            barTrim.localScale = new Vector3(baseWidth * growth + .08f, s.y, s.z);
            Vector3 p = barTrim.position;
            barTrim.position = new Vector3(0f, p.y, baseFrontZ - .015f);
        }

        // Side bar extensions follow the widened counter so there is never a gap.
        float segmentWidth = 2.25f;
        for (int i = 0; i < barExtensionSegments.Length; i++)
        {
            var segment = barExtensionSegments[i];
            if (!segment) continue;
            float side = i == 0 ? -1f : 1f;
            Vector3 p = segment.position;
            segment.position = new Vector3(side * (halfWidth + segmentWidth * .5f - .02f), p.y, p.z);
        }
        for (int i = 0; i < barExtensionStools.Length; i++)
        {
            var stool = barExtensionStools[i];
            if (!stool) continue;
            float side = i < 2 ? -1f : 1f;
            float slot = i % 2 == 0 ? .55f : 1.72f;
            Vector3 p = stool.position;
            stool.position = new Vector3(side * (halfWidth + slot), p.y, -.65f);
        }
    }

    void ApplyLevel(int level)
    {
        if (level == shownLevel) return;
        shownLevel = level;
        int active = 0;
        for (int i = 0; i < levelGroups.Length; i++)
        {
            var group = levelGroups[i];
            if (!group) continue;
            bool shouldBeActive = level >= i + 2;
            if (group.gameObject.activeSelf != shouldBeActive) group.gameObject.SetActive(shouldBeActive);
            if (shouldBeActive) active++;
        }
        ActiveLevelTiers = active;
    }

    void SyncTables()
    {
        int owned = CatMafiaStore.TablesBought;
        if (owned == shownTables) return;
        bool grew = owned > shownTables;
        shownTables = owned;
        int active = 0;
        for (int i = 0; i < tableUpgrades.Length; i++)
        {
            var tableGo = tableUpgrades[i];
            if (!tableGo) continue;
            bool shouldBeActive = i < owned;
            if (tableGo.activeSelf != shouldBeActive) tableGo.SetActive(shouldBeActive);
            if (!shouldBeActive) continue;
            active++;
            if (grew && i == owned - 1)
            {
                var table = tableGo.GetComponentInChildren<CatMafiaRoundTable>(true);
                if (table) table.RegisterSeats();
                if (manager) manager.RefreshChairs();
                if (manager) manager.NotifyTavernExpanded();
            }
        }
        ActiveTableUpgrades = active;
    }

    void SyncBar()
    {
        int owned = CatMafiaStore.BarBought;
        if (owned == shownBar) return;
        bool bought = owned > shownBar;
        shownBar = owned;
        if (!barUpgrade) return;
        bool shouldBeActive = owned > 0;
        if (barUpgrade.activeSelf != shouldBeActive) barUpgrade.SetActive(shouldBeActive);
        if (shouldBeActive && bought && manager)
        {
            manager.RefreshChairs();
            manager.NotifyTavernExpanded();
        }
    }

    void SyncDecor()
    {
        if (chandelierUpgrade && chandelierUpgrade.activeSelf != CatMafiaStore.ChandelierBought)
            chandelierUpgrade.SetActive(CatMafiaStore.ChandelierBought);
        shownChandelier = CatMafiaStore.ChandelierBought;
        if (premiumUpgrade && premiumUpgrade.activeSelf != CatMafiaStore.PremiumBought)
            premiumUpgrade.SetActive(CatMafiaStore.PremiumBought);
        shownPremium = CatMafiaStore.PremiumBought;
    }
}
