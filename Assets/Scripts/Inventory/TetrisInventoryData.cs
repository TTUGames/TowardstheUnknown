using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A grid of artifacts, the model shown by a <c>TetrisInventory</c>: the player's inventory or a chest
/// </summary>
public class TetrisInventoryData
{
    public static readonly Vector2Int DefaultGridSize = new Vector2Int(5, 5);

    public Vector2Int gridSize { get; private set; }

    private TetrisInventoryItem[,] inventoryGrid;

    private readonly List<TetrisInventoryItem> inventoryItems = new List<TetrisInventoryItem>();
    private readonly List<Artifact> artifacts = new List<Artifact>();

    /// <summary>
    /// Fired when an item is added or removed
    /// </summary>
    public event Action Changed;

    public IReadOnlyList<TetrisInventoryItem> Items => inventoryItems;

    /// <summary>
    /// The artifacts of the items, in the order they were added: one moved within the grid keeps its place
    /// </summary>
    public IReadOnlyList<Artifact> Artifacts => artifacts;

    public TetrisInventoryData(Vector2Int gridSize)
    {
        this.gridSize = gridSize;
        inventoryGrid = new TetrisInventoryItem[gridSize.x, gridSize.y];
    }

    /// <summary>
    /// Creates an inventory of default size containing the artifacts, each placed in the first slot available
    /// </summary>
    public static TetrisInventoryData FromArtifacts(IEnumerable<Artifact> artifacts)
    {
        TetrisInventoryData data = new TetrisInventoryData(DefaultGridSize);
        data.Replace(artifacts);
        return data;
    }

    /// <summary>
    /// Empties the grid, then places the artifacts in the first slots available; those that don't fit are left out
    /// </summary>
    public void Replace(IEnumerable<Artifact> newArtifacts)
    {
        foreach (TetrisInventoryItem item in new List<TetrisInventoryItem>(inventoryItems))
            RemoveItem(item);
        foreach (Artifact artifact in newArtifacts)
        {
            TetrisInventoryItem item = new TetrisInventoryItem() { itemData = artifact };
            if (FindSlotForItem(item, out Vector2Int slot))
                AddItem(slot, item);
        }
    }

    public bool SlotToItem(Vector2Int slot, out TetrisInventoryItem item)
    {
        item = inventoryGrid[slot.x, slot.y];
        return item != null;
    }

    public bool CanPlace(Vector2Int slot, TetrisInventoryItem item)
    {
        foreach (Vector2Int itemSlot in item.RotatedSlots())
        {
            int x = slot.x + itemSlot.x;
            int y = slot.y + itemSlot.y;
            if (x < 0 || x >= gridSize.x || y < 0 || y >= gridSize.y || inventoryGrid[x, y] != null)
                return false;
        }
        return true;
    }

    /// <summary>
    /// Whether the item would fit at the slot but for a single other one, <paramref name="under"/>, which could make way for it
    /// </summary>
    public bool CanSwap(Vector2Int slot, TetrisInventoryItem item, out TetrisInventoryItem under)
    {
        under = null;
        foreach (Vector2Int itemSlot in item.RotatedSlots())
        {
            int x = slot.x + itemSlot.x, y = slot.y + itemSlot.y;
            if (x < 0 || x >= gridSize.x || y < 0 || y >= gridSize.y) return false;
            TetrisInventoryItem there = inventoryGrid[x, y];
            if (there == null || there == under) continue;
            if (under != null) return false;
            under = there;
        }
        return under != null;
    }

    /// <param name="index">Its place in the order of the artifacts (the skills' keys), the end by default</param>
    public void AddItem(Vector2Int slot, TetrisInventoryItem item, int index = -1)
    {
        foreach (Vector2Int itemSlot in item.RotatedSlots())
            inventoryGrid[slot.x + itemSlot.x, slot.y + itemSlot.y] = item;

        if (index < 0 || index > inventoryItems.Count) index = inventoryItems.Count;
        inventoryItems.Insert(index, item);
        artifacts.Insert(index, item.itemData);
        item.slot = slot;
        Changed?.Invoke();
    }

    /// <summary>
    /// Lays saved items out, each at its slot and rotation, in the order of the skills: one whose artifact
    /// <paramref name="artifactOf"/> doesn't give, or that doesn't fit, is left out
    /// </summary>
    public void Place(IEnumerable<RunSave.Item> items, Func<string, Artifact> artifactOf)
    {
        foreach (RunSave.Item saved in items)
        {
            Artifact artifact = artifactOf(saved.artifact);
            var item = new TetrisInventoryItem { itemData = artifact, rotation = saved.rotation };
            if (artifact != null && CanPlace(saved.slot, item)) AddItem(saved.slot, item);
            else Debug.LogWarning("Saved artifact " + (artifact == null ? "not found: " : "doesn't fit: ") + saved.artifact);
        }
    }

    /// <summary>
    /// The item's place in the order of the artifacts, -1 if it isn't in the grid
    /// </summary>
    public int IndexOf(TetrisInventoryItem item) => inventoryItems.IndexOf(item);

    public void RemoveItem(TetrisInventoryItem item)
    {
        foreach (Vector2Int itemSlot in item.RotatedSlots())
            inventoryGrid[item.slot.x + itemSlot.x, item.slot.y + itemSlot.y] = null;

        inventoryItems.Remove(item);
        artifacts.Remove(item.itemData);
        Changed?.Invoke();
    }

    public bool FindSlotForItem(TetrisInventoryItem item, out Vector2Int foundSlot)
    {
        for (int x = 0; x < gridSize.x; x++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                foundSlot = new Vector2Int(x, y);
                if (CanPlace(foundSlot, item))
                    return true;
            }
        }

        foundSlot = Vector2Int.zero;
        return false;
    }
}
