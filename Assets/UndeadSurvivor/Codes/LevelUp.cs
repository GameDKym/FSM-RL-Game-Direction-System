using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System.Linq;

public class LevelUp : MonoBehaviour
{
    RectTransform rect;
    Item[] items;

    [Header("# Weighted Selection Settings")]
    [SerializeField] private bool useWeightedSelection = true;
    [SerializeField] private AnimationCurve levelWeightCurve = AnimationCurve.EaseInOut(0, 1, 1, 0.1f);
    [SerializeField] private float baseWeight = 100f;
    [SerializeField] private float maxLevelPenalty = 0.05f;

    [Header("# Debug Info")]
    [SerializeField] private bool showWeightDebug = false;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        items = GetComponentsInChildren<Item>(true);

        if (levelWeightCurve.keys.Length <= 1)
        {
            levelWeightCurve = AnimationCurve.EaseInOut(0, 1, 1, 0.1f);
        }
    }

    public void Show()
    {
        Next();
        rect.localScale = Vector3.one;
        GameManager.instance.Stop();
        AudioManager.instance.PlayerSfx(AudioManager.Sfx.LevelUp);
        AudioManager.instance.EfectBgm(true);
    }

    public void Hide()
    {
        rect.localScale = Vector3.zero;
        GameManager.instance.Resume();
        AudioManager.instance.PlayerSfx(AudioManager.Sfx.Select);
        AudioManager.instance.EfectBgm(false);
    }

    public void Select(int index)
    {
        items[index].OnClick();
    }

    void Next()
    {
        foreach (Item item in items)
        {
            item.gameObject.SetActive(false);
        }

        if (useWeightedSelection)
        {
            SelectItemsWithWeight();
        }
        else
        {
            SelectItemsRandomly(); //  
        }
    }

    void SelectItemsWithWeight()
    {
        List<int> selectedIndices = new List<int>();
        List<ItemWeight> availableItems = new List<ItemWeight>();

        for (int i = 0; i < items.Length; i++)
        {
            Item item = items[i];
            float weight = CalculateItemWeight(item);

            if (weight > 0)
            {
                availableItems.Add(new ItemWeight { index = i, weight = weight, item = item });
            }
        }

        if (showWeightDebug)
        {
            Debug.Log("===  ġ  ===");
            foreach (var itemWeight in availableItems)
            {
                Debug.Log($"{itemWeight.item.data.itemName} (Lv.{itemWeight.item.level}) - ġ: {itemWeight.weight:F2}");
            }
        }

        for (int selectCount = 0; selectCount < 3 && availableItems.Count > 0; selectCount++)
        {
            int selectedIndex = SelectWeightedRandom(availableItems);
            selectedIndices.Add(availableItems[selectedIndex].index);

            if (showWeightDebug)
            {
                Debug.Log($"õ: {availableItems[selectedIndex].item.data.itemName}");
            }

            availableItems.RemoveAt(selectedIndex);
        }

        foreach (int index in selectedIndices)
        {
            items[index].gameObject.SetActive(true);
        }

        while (selectedIndices.Count < 3)
        {
            int healItemIndex = Random.Range(4, items.Length);
            if (!selectedIndices.Contains(healItemIndex))
            {
                selectedIndices.Add(healItemIndex);
                items[healItemIndex].gameObject.SetActive(true);
            }
        }
    }

    float CalculateItemWeight(Item item)
    {
        if (item.level >= item.data.damages.Length)
        {
            return baseWeight * maxLevelPenalty;
        }

        float levelProgress = (float)item.level / item.data.damages.Length;

        float weightMultiplier = levelWeightCurve.Evaluate(levelProgress);

        float finalWeight = baseWeight * weightMultiplier;

        switch (item.data.itemType)
        {
            case ItemData.ItemType.Heal:
                finalWeight *= 0.3f;
                break;
            case ItemData.ItemType.Melee:
            case ItemData.ItemType.Range:
                break;
            case ItemData.ItemType.Glove:
            case ItemData.ItemType.Shoe:
                finalWeight *= 0.8f;
                break;
        }

        return Mathf.Max(0.1f, finalWeight);
    }

    int SelectWeightedRandom(List<ItemWeight> items)
    {
        float totalWeight = items.Sum(item => item.weight);
        float randomValue = Random.Range(0f, totalWeight);
        float currentWeight = 0f;

        for (int i = 0; i < items.Count; i++)
        {
            currentWeight += items[i].weight;
            if (randomValue <= currentWeight)
            {
                return i;
            }
        }

        return items.Count - 1; // fallback
    }

    void SelectItemsRandomly()
    {
        int[] ran = new int[3];
        while (true)
        {
            ran[0] = Random.Range(0, items.Length);
            ran[1] = Random.Range(0, items.Length);
            ran[2] = Random.Range(0, items.Length);
            if (ran[0] != ran[1] && ran[0] != ran[2] && ran[1] != ran[2])
                break;
        }

        for (int index = 0; index < ran.Length; index++)
        {
            Item ranItem = items[ran[index]];
            if (ranItem.level >= ranItem.data.damages.Length)
            {
                items[Random.Range(4, items.Length)].gameObject.SetActive(true);
            }
            else
            {
                ranItem.gameObject.SetActive(true);
            }
        }
    }

    [System.Serializable]
    public struct ItemWeight
    {
        public int index;
        public float weight;
        public Item item;
    }

    [ContextMenu("Test Weight Calculation")]
    public void TestWeightCalculation()
    {
        Debug.Log("===   ġ ׽Ʈ ===");
        for (int i = 0; i < items.Length; i++)
        {
            float weight = CalculateItemWeight(items[i]);
            string itemName = items[i].data.itemName;
            int level = items[i].level;
            int maxLevel = items[i].data.damages.Length;

            Debug.Log($"{itemName} - Lv.{level}/{maxLevel} - ġ: {weight:F2}");
        }
    }

    [ContextMenu("Toggle Weight Debug")]
    public void ToggleWeightDebug()
    {
        showWeightDebug = !showWeightDebug;
        Debug.Log($"ġ : {(showWeightDebug ? "ON" : "OFF")}");
    }

    [ContextMenu("Toggle Weighted Selection")]
    public void ToggleWeightedSelection()
    {
        useWeightedSelection = !useWeightedSelection;
        Debug.Log($"ġ : {(useWeightedSelection ? "ON" : "OFF")}");
    }
}