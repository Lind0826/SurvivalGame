using System;
using UnityEngine;

public class SpiritRewardManager : MonoBehaviour
{
    public const ElementType FirstElement = ElementType.Fire;
    public const ElementType LastElement = ElementType.Earth;

    public static SpiritRewardManager Instance { get; private set; }

    private readonly int[] owned = new int[(int)LastElement + 1];
    private readonly int[] pending = new int[(int)LastElement + 1];

    public event Action InventoryChanged;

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

    public void GrantSpirits(ElementType element, int count)
    {
        if (!IsSpiritElement(element) || count <= 0) return;

        owned[(int)element] += count;
        InventoryChanged?.Invoke();
    }

    public bool TrySpendSpirits(ElementType element, int count)
    {
        if (count <= 0 || GetCount(element) < count) return false;

        owned[(int)element] -= count;
        InventoryChanged?.Invoke();
        return true;
    }

    public void ClaimPendingSpirits()
    {
        bool changed = false;
        for (int i = (int)FirstElement; i <= (int)LastElement; i++)
        {
            if (pending[i] == 0) continue;

            owned[i] += pending[i];
            pending[i] = 0;
            changed = true;
        }

        if (changed)
            InventoryChanged?.Invoke();
    }

    public void DiscardPendingSpirits() => Array.Clear(pending, 0, pending.Length);
}
