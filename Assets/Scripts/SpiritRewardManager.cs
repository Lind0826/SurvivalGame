using System;
using UnityEngine;

public class SpiritRewardManager : MonoBehaviour
{
    public const ElementType FirstElement = ElementType.Fire;
    public const ElementType LastElement = ElementType.Earth;

    public static SpiritRewardManager Instance { get; private set; }

    private readonly int[] owned = new int[(int)LastElement + 1];
    private readonly int[] pending = new int[(int)LastElement + 1];

    [Header("정령 카드 (비워 두면 Resources/SpiritCards 사용)")]
    [SerializeField] private Sprite fireCard, waterCard, earthCard, windCard;
    [SerializeField] private Sprite fireSD, waterSD, earthSD, windSD;
    [SerializeField] private Sprite cardBack;

    public static readonly ElementType[] DisplayOrder =
        { ElementType.Fire, ElementType.Water, ElementType.Earth, ElementType.Wind };

    public Sprite CardBack => cardBack != null ? cardBack : Resources.Load<Sprite>("SpiritCards/Spirit_Back");

    public Sprite GetArt(ElementType element, bool small)
    {
        Sprite art = element switch
        {
            ElementType.Fire => small ? fireSD : fireCard,
            ElementType.Water => small ? waterSD : waterCard,
            ElementType.Earth => small ? earthSD : earthCard,
            ElementType.Wind => small ? windSD : windCard,
            _ => null
        };
        if (art != null || !IsSpiritElement(element)) return art;
        return Resources.Load<Sprite>($"SpiritCards/Spirit_{element}_{(small ? "SD" : "Card")}");
    }

    public event Action InventoryChanged;
    public int Gold { get; private set; } = 1000000;
    public int MatchGold { get; private set; }
    public void BeginRewards()
    {
        MatchGold = 0;
        DiscardPendingSpirits();
    }

    public void AwardGold(int amount)
    {
        if (amount <= 0 || GameFlowManager.Instance?.currentState != GameFlowManager.FlowState.Playing) return;
        Gold += amount;
        MatchGold += amount;
        InventoryChanged?.Invoke();
    }

    public bool TryPay(int gold, ElementType element = ElementType.None, int spirits = 0)
    {
        if (gold < 0 || spirits < 0 || Gold < gold || GetCount(element) < spirits) return false;
        Gold -= gold;
        if (spirits > 0) owned[(int)element] -= spirits;
        InventoryChanged?.Invoke();
        return true;
    }

    public int TotalOwned =>
        GetCount(ElementType.Fire) + GetCount(ElementType.Water) +
        GetCount(ElementType.Wind) + GetCount(ElementType.Earth);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        for (int i = (int)FirstElement; i <= (int)LastElement; i++) owned[i] = 1000;
        DontDestroyOnLoad(gameObject);
    }

    public static string GetName(ElementType element) => element switch
    {
        ElementType.Fire => "불",
        ElementType.Water => "물",
        ElementType.Wind => "바람",
        ElementType.Earth => "흙",
        _ => ""
    };

    private static bool IsSpiritElement(ElementType element) =>
        element is >= FirstElement and <= LastElement;

    public int GetCount(ElementType element) => IsSpiritElement(element) ? owned[(int)element] : 0;

    public void AddPendingSpirits(ElementType element, int count)
    {
        if (IsSpiritElement(element) && count > 0)
            pending[(int)element] += count;
    }

    public int ClaimPendingSpirits() => ClaimPendingSpirits(out _);

    public int ClaimPendingSpirits(out int[] amounts)
    {
        amounts = (int[])pending.Clone();
        int claimed = 0;
        for (int i = (int)FirstElement; i <= (int)LastElement; i++)
        {
            if (pending[i] == 0) continue;

            owned[i] += pending[i];
            claimed += pending[i];
            pending[i] = 0;
        }

        if (claimed > 0) InventoryChanged?.Invoke();
        return claimed;
    }

    public void DiscardPendingSpirits() => Array.Clear(pending, 0, pending.Length);
}
