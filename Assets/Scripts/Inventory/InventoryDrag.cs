using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Moves the artifacts between the open grids: pressing one shows its info, dragging it (past
/// <see cref="EditionProfile.inventoryDragThreshold"/> panel points) takes it in hand where it was grabbed, or by its
/// first slot as the original (<see cref="EditionProfile.grabWhereClicked"/>), the rotate action turns it and releasing drops it on the slots under it, or back where it was taken.
/// Dropped on a single other artifact, it takes its place and that one comes in hand (<see cref="EditionProfile.pieceSwap"/>), until a click drops it.
/// A gamepad points with a cursor going from slot to slot across the open grids (<see cref="PadMove"/>): it stands for
/// the pointer, so that taking (<see cref="PadGrab"/>, pressed again to drop), turning and storing work as with the mouse
/// </summary>
public class InventoryDrag
{
    private readonly VisualElement root;
    private readonly VisualElement hand;
    private readonly System.Func<IEnumerable<TetrisInventory>> openInventories;
    private readonly System.Action<Artifact> showInfo;
    private readonly GameObject soundEmitter;
    private readonly UISounds sounds;

    private Vector2? pressPosition;
    private ArtifactPiece itemInHandImage;
    private TetrisInventory originInventory;
    private TetrisInventoryItem itemInHand;
    private Vector2Int originSlot;
    private int originRotation;
    // Its place in the order of its grid's artifacts: put back in the same grid, it keeps it, and so its skill key
    private int originIndex;
    // From the center of the item's first slot to the pointer, kept while the item is in hand
    private Vector2 grabOffset;
    // The placement last previewed for the item in hand: a move of the pointer over the same slot previews nothing new
    private TetrisInventory previewInventory;
    private Vector2Int previewSlot;
    private int previewRotation;

    /// <summary>
    /// The item taken in hand, out of its grid while it is held; null when none
    /// </summary>
    public TetrisInventoryItem ItemInHand => itemInHand;

    /// <summary>
    /// Raised when an item is taken in hand and when it is put down
    /// </summary>
    public event System.Action HandChanged;

    /// <param name="root">The screen receiving the pointer events</param>
    /// <param name="hand">The layer drawing the item in hand, over the grids</param>
    public InventoryDrag(VisualElement root, VisualElement hand, System.Func<IEnumerable<TetrisInventory>> openInventories, System.Action<Artifact> showInfo, GameObject soundEmitter, UISounds sounds)
    {
        this.root = root;
        this.hand = hand;
        this.openInventories = openInventories;
        this.showInfo = showInfo;
        this.soundEmitter = soundEmitter;
        this.sounds = sounds;
        root.RegisterCallback<PointerDownEvent>(OnPointerDown);
        root.RegisterCallback<PointerMoveEvent>(OnPointerMove);
        root.RegisterCallback<PointerUpEvent>(OnPointerUp);
    }

    // The slot under the gamepad's cursor, and its frame drawn over the grids
    private TetrisInventory padInventory;
    private Vector2Int padSlot;
    private readonly VisualElement padCursor = new() { pickingMode = PickingMode.Ignore };
    private const string PadCursorClassName = "inventory-cursor";

    private bool IsOpen(TetrisInventory inventory)
    {
        foreach (TetrisInventory open in openInventories())
            if (open == inventory) return true;
        return false;
    }

    /// <summary>
    /// Shows the gamepad's cursor, or hides it (the mouse plays, the screen is closed), and keeps it on its slot as the
    /// panels move: to call every frame the screen is open
    /// </summary>
    public void ShowPadCursor(bool shown)
    {
        if (!shown)
        {
            padCursor.RemoveFromHierarchy();
            return;
        }
        if (padInventory == null || !IsOpen(padInventory)) ResetPadCursor();
        if (padCursor.parent != hand)
        {
            padCursor.AddToClassList(PadCursorClassName);
            hand.Add(padCursor);
            PadPoint();
        }
        Vector2 center = hand.WorldToLocal(padInventory.SlotCenter(padSlot));
        padCursor.style.left = center.x - TetrisInventory.CellSize / 2;
        padCursor.style.top = center.y - TetrisInventory.CellSize / 2;
        padCursor.BringToFront();
    }

    /// <summary>
    /// Puts the gamepad's cursor on the first artifact of the last grid opened (the chest's, to take from), on that grid's
    /// top left slot when it is empty
    /// </summary>
    public void ResetPadCursor()
    {
        foreach (TetrisInventory inventory in openInventories()) padInventory = inventory;
        padSlot = padInventory.Data.Items.Count > 0 ? padInventory.Data.Items[0].slot : new Vector2Int(0, padInventory.Data.gridSize.y - 1);
    }

    /// <summary>
    /// Moves the gamepad's cursor to the nearest slot in a direction (x to the right, y up), of its grid or of the other
    /// open one past its edge; the item in hand follows
    /// </summary>
    public void PadMove(Vector2Int direction)
    {
        if (padInventory == null || !IsOpen(padInventory)) ResetPadCursor();
        Vector2 from = padInventory.SlotCenter(padSlot);
        //Panel coordinates go down
        Vector2 along = new Vector2(direction.x, -direction.y);
        float best = Mathf.Infinity;
        TetrisInventory bestInventory = null;
        Vector2Int bestSlot = Vector2Int.zero;
        foreach (TetrisInventory inventory in openInventories())
            for (int x = 0; x < inventory.Data.gridSize.x; x++)
                for (int y = 0; y < inventory.Data.gridSize.y; y++)
                {
                    Vector2 delta = inventory.SlotCenter(new Vector2Int(x, y)) - from;
                    float distance = Vector2.Dot(delta, along);
                    if (distance < TetrisInventory.CellSize / 2) continue;
                    // A slot aside counts as further: the cursor keeps its row or column when it can
                    float score = distance + (delta - along * distance).magnitude * 2f;
                    if (score >= best) continue;
                    best = score;
                    bestInventory = inventory;
                    bestSlot = new Vector2Int(x, y);
                }
        if (bestInventory == null) return;
        padInventory = bestInventory;
        padSlot = bestSlot;
        PadPoint();
    }

    // The cursor's slot is hovered as the pointer hovers it: the item in hand follows, an item under it is highlighted
    private void PadPoint()
    {
        Vector2 position = padInventory.SlotCenter(padSlot);
        if (itemInHand != null) Follow(position);
        else HighlightHoveredItem(position);
    }

    /// <summary>
    /// Takes the artifact under the gamepad's cursor in hand, or drops the one in hand there (back where it was taken
    /// when it doesn't fit)
    /// </summary>
    public void PadGrab()
    {
        if (padInventory == null || !IsOpen(padInventory)) return;
        Vector2 position = padInventory.SlotCenter(padSlot);
        if (itemInHand != null)
        {
            Drop(position);
            HighlightHoveredItem(position);
            return;
        }
        if (!TryGetHoveredItem(position, out _, out TetrisInventoryItem item)) return;
        sounds.artifactClick.Post(soundEmitter);
        showInfo(item.itemData);
        Grab(position, position);
    }

    /// <summary>
    /// Stores the artifact under the gamepad's cursor in the other open grid, as a double click does
    /// </summary>
    public void PadStore()
    {
        if (itemInHand != null || padInventory == null || !IsOpen(padInventory)) return;
        TryStore(padInventory.SlotCenter(padSlot));
        HighlightHoveredItem(padInventory.SlotCenter(padSlot));
    }

    /// <summary>
    /// Turns the item in hand a quarter counterclockwise, or clockwise; called by the rotate input action
    /// </summary>
    public void Rotate(bool clockwise = false)
    {
        if (itemInHand == null) return;
        sounds.artifactRotate.Post(soundEmitter);
        itemInHand.rotation = (itemInHand.rotation + (clockwise ? 270 : 90)) % 360;
        // The item turns around the pointer, which stays on the same part of it
        grabOffset = clockwise ? new Vector2(-grabOffset.y, grabOffset.x) : new Vector2(grabOffset.y, -grabOffset.x);
        TetrisInventory.SetRotation(itemInHandImage, itemInHand);
        Follow(PointerPanelPosition);
        // Placed and turned at once, it swings there from its former orientation (the original's didn't swing)
        if (Edition.Profile.pieceTurnAnimation) itemInHandImage.PlayTurn(clockwise);
    }

    /// <summary>
    /// Puts the item in hand back where it was taken, to call before closing the inventories
    /// </summary>
    public void CancelDrag()
    {
        pressPosition = null;
        if (itemInHand == null) return;
        itemInHand.rotation = originRotation;
        originInventory.AddItem(originSlot, itemInHand, false, originIndex);
        ClearItemInHand();
    }

    // The item of the last press that wasn't dragged: a double click is two presses on it, not a press right after a drop
    private TetrisInventoryItem clickedItem;

    private void OnPointerDown(PointerDownEvent evt)
    {
        // An artifact swapped into the hand is held without the button: this click will drop it, on its release
        if (evt.button != 0 || itemInHand != null) return;
        bool onItem = TryGetHoveredItem(evt.position, out _, out TetrisInventoryItem item);
        bool doubleClick = evt.clickCount == 2 && onItem && item == clickedItem;
        clickedItem = onItem ? item : null;
        if (doubleClick && itemInHand == null && TryStore(evt.position))
        {
            clickedItem = null;
            return;
        }
        // Only a press on an artifact clicks, not one on an empty slot or beside the grids, unless the edition clicks them all
        if (onItem || !Edition.Profile.clickOnArtifactsOnly) sounds.artifactClick.Post(soundEmitter);
        if (onItem)
        {
            showInfo(item.itemData);
            pressPosition = evt.position;
            root.CapturePointer(evt.pointerId);
        }
    }

    /// <summary>
    /// A double click found no room for its artifact in this grid
    /// </summary>
    public event System.Action<TetrisInventory> StoreRefused;

    /// <summary>
    /// A double click on an artifact puts it in the first slot of the other open grid it fits in, in any of its rotations:
    /// from the chest to the player's grid, or back; one that fits nowhere stays, refused
    /// </summary>
    /// <returns>Whether the click was on an artifact while two grids are open</returns>
    public bool TryStore(Vector2 pointer)
    {
        if (!TryGetHoveredItem(pointer, out TetrisInventory from, out TetrisInventoryItem item)) return false;
        TetrisInventory to = null;
        foreach (TetrisInventory inventory in openInventories())
            if (inventory != from) to = inventory;
        if (to == null) return false;
        pressPosition = null;
        int rotation = item.rotation, index = from.Data.IndexOf(item);
        from.Data.RemoveItem(item);
        for (int turn = 0; turn < 4; turn++)
        {
            item.rotation = (rotation + 90 * turn) % 360;
            if (to.Data.FindSlotForItem(item, out Vector2Int slot))
            {
                sounds.artifactDrop.Post(soundEmitter);
                to.AddItem(slot, item);
                showInfo(item.itemData);
                return true;
            }
        }
        (Edition.Profile.refusalFeedback ? sounds.artifactRefused : sounds.artifactDrop).Post(soundEmitter);
        item.rotation = rotation;
        from.AddItem(item.slot, item, true, index);
        StoreRefused?.Invoke(to);
        return true;
    }

    private void OnPointerMove(PointerMoveEvent evt)
    {
        if (itemInHand != null)
            Follow(evt.position);
        else if (pressPosition.HasValue && Vector2.Distance(pressPosition.Value, evt.position) > Edition.Profile.inventoryDragThreshold)
            Grab(pressPosition.Value, evt.position);
        else
            HighlightHoveredItem(evt.position);
    }

    private void HighlightHoveredItem(Vector2 pointer)
    {
        TryGetHoveredItem(pointer, out TetrisInventory hovered, out TetrisInventoryItem item);
        foreach (TetrisInventory inventory in openInventories())
            inventory.SetHoveredItem(inventory == hovered ? item : null);
        //Hovering an artifact shows its info, which stays once the pointer leaves it
        if (item != null && item != lastHoveredItem && Edition.Profile.hoverArtifactInfo) showInfo(item.itemData);
        lastHoveredItem = item;
    }

    private TetrisInventoryItem lastHoveredItem;

    private void OnPointerUp(PointerUpEvent evt)
    {
        if (evt.button != 0) return;
        pressPosition = null;
        root.ReleasePointer(evt.pointerId);
        if (itemInHand == null) return;
        Drop(evt.position);
        // Swapped: the other artifact follows the pointer, wherever it goes, until the next click
        if (itemInHand != null) root.CapturePointer(evt.pointerId);
    }

    private void Grab(Vector2 pressedAt, Vector2 pointer)
    {
        pressPosition = null;
        clickedItem = null;
        if (!TryGetHoveredItem(pressedAt, out TetrisInventory inventory, out TetrisInventoryItem item)) return;
        sounds.artifactPick.Post(soundEmitter);
        originInventory = inventory;
        itemInHand = item;
        originSlot = item.slot;
        originRotation = item.rotation;
        originIndex = inventory.Data.IndexOf(item);
        // The original's piece jumped to hold its first slot's center under the pointer
        grabOffset = Edition.Profile.grabWhereClicked ? pressedAt - inventory.SlotCenter(item.slot) : Vector2.zero;
        inventory.Data.RemoveItem(item);
        inventory.SetHoveredItem(null);

        ShowInHand(inventory, pointer);
    }

    private void ShowInHand(TetrisInventory inventory, Vector2 pointer)
    {
        itemInHandImage = inventory.CreateItemImage(itemInHand);
        itemInHandImage.Hold(GrabbedPoint(itemInHand));
        hand.Add(itemInHandImage);
        Follow(pointer);
        HandChanged?.Invoke();
    }

    // Puts the item in hand in the place of the only one under it, which comes in hand: false, nothing changed, when several
    // are under it or when the other one would have no room left to go back to if it isn't dropped elsewhere
    private bool TrySwap(TetrisInventory inventory, Vector2Int slot, Vector2 pointer)
    {
        if (!Edition.Profile.pieceSwap || !inventory.Data.CanSwap(slot, itemInHand, out TetrisInventoryItem under)) return false;
        TetrisInventoryItem placed = itemInHand;
        bool sameGrid = inventory == originInventory;
        Vector2Int underSlot = under.slot;
        Vector2 underOffset = pointer - inventory.SlotCenter(underSlot);
        bool pointed = TryGetHoveredItem(pointer, out _, out TetrisInventoryItem pointedItem) && pointedItem == under;
        int underIndex = inventory.Data.IndexOf(under);
        inventory.Data.RemoveItem(under);
        // The skills keep their keys: each one's place is counted with the other out of the grid
        inventory.AddItem(slot, placed, false, !sameGrid ? -1 : underIndex < originIndex ? originIndex - 1 : originIndex);
        if (!FindHome(under, inventory, out TetrisInventory home, out Vector2Int homeSlot, out int homeRotation))
        {
            inventory.Data.RemoveItem(placed);
            inventory.AddItem(underSlot, under, false, underIndex);
            return false;
        }
        sounds.artifactDrop.Post(soundEmitter);
        int homeIndex = home != inventory ? -1 : sameGrid && originIndex <= underIndex ? underIndex + 1 : underIndex;
        ClearItemInHand();
        itemInHand = under;
        originInventory = home;
        originSlot = homeSlot;
        originRotation = homeRotation;
        originIndex = homeIndex;
        // Held where the pointer is on it, else by its first slot
        grabOffset = pointed && Edition.Profile.grabWhereClicked ? underOffset : Vector2.zero;
        showInfo(under.itemData);
        ShowInHand(inventory, pointer);
        return true;
    }

    // Where an item out of the grids goes back if it isn't dropped: where the item just placed came from, else the first slot
    // free, in its own grid before the other one; in its rotation first
    private bool FindHome(TetrisInventoryItem item, TetrisInventory own, out TetrisInventory home, out Vector2Int slot, out int rotation)
    {
        int held = item.rotation;
        home = own;
        slot = originSlot;
        rotation = held;
        if (own == originInventory && own.Data.CanPlace(slot, item)) return true;
        foreach (TetrisInventory inventory in own == originInventory ? new[] { own } : new[] { own, originInventory })
            for (int turn = 0; turn < 4; turn++)
            {
                item.rotation = rotation = (held + 90 * turn) % 360;
                bool found = inventory.Data.FindSlotForItem(item, out slot);
                item.rotation = held;
                home = inventory;
                if (found) return true;
            }
        return false;
    }

    private void Drop(Vector2 pointer)
    {
        if (TryGetHoveredSlot(pointer - grabOffset, out TetrisInventory inventory, out Vector2Int slot) && inventory.Data.CanPlace(slot, itemInHand))
        {
            sounds.artifactDrop.Post(soundEmitter);
            inventory.AddItem(slot, itemInHand, false, inventory == originInventory ? originIndex : -1);
        }
        else if (inventory != null && TrySwap(inventory, slot, pointer)) return;
        else
        {
            (Edition.Profile.refusalFeedback ? sounds.artifactRefused : sounds.artifactDrop).Post(soundEmitter);
            itemInHand.rotation = originRotation;
            // Dropped where it doesn't fit, or outside the grids, it shakes back home
            originInventory.AddItem(originSlot, itemInHand, true, originIndex);
        }
        ClearItemInHand();
    }

    private void ClearItemInHand()
    {
        foreach (TetrisInventory inventory in openInventories())
            inventory.ClearPreview();
        itemInHand = null;
        originInventory = null;
        previewInventory = null;
        itemInHandImage.RemoveFromHierarchy();
        itemInHandImage = null;
        HandChanged?.Invoke();
    }

    /// <summary>
    /// The item in hand follows the pointer, which stays where it grabbed the item
    /// </summary>
    private void Follow(Vector2 pointer)
    {
        if (itemInHandImage == null) return;
        Vector2 firstSlotCenter = pointer - grabOffset;
        Vector2 local = hand.WorldToLocal(firstSlotCenter);
        TetrisInventory.PlaceItemImage(itemInHandImage, itemInHand, local + new Vector2(-TetrisInventory.CellSize, TetrisInventory.CellSize) / 2);

        // The slots the item would fill light up, green if it fits
        TryGetHoveredSlot(firstSlotCenter, out TetrisInventory hovered, out Vector2Int slot);
        if (hovered == previewInventory && slot == previewSlot && itemInHand.rotation == previewRotation) return;
        previewInventory = hovered;
        previewSlot = slot;
        previewRotation = itemInHand.rotation;
        foreach (TetrisInventory inventory in openInventories())
        {
            if (inventory == hovered) inventory.PreviewPlacement(slot, itemInHand);
            else inventory.ClearPreview();
        }
    }

    /// <summary>
    /// The point of the item under the pointer, in its piece's unrotated coordinates (y down): the grab offset turned back
    /// by the item's rotation, from the center of its first slot. The same point whatever the item's later rotations
    /// </summary>
    private Vector2 GrabbedPoint(TetrisInventoryItem item)
    {
        Vector2 offset = grabOffset;
        // The inverse of the quarter turn Rotate applies to the offset
        for (int i = 0; i < item.rotation / 90; i++)
            offset = new Vector2(-offset.y, offset.x);
        const float cell = TetrisInventory.CellSize;
        return new Vector2(cell / 2, item.Size.y * cell - cell / 2) + offset;
    }

    private bool TryGetHoveredSlot(Vector2 panelPosition, out TetrisInventory inventory, out Vector2Int slot)
    {
        foreach (TetrisInventory openInventory in openInventories())
            if (openInventory.PanelToSlot(panelPosition, out slot))
            {
                inventory = openInventory;
                return true;
            }
        inventory = null;
        slot = Vector2Int.zero;
        return false;
    }

    private bool TryGetHoveredItem(Vector2 panelPosition, out TetrisInventory inventory, out TetrisInventoryItem item)
    {
        item = null;
        return TryGetHoveredSlot(panelPosition, out inventory, out Vector2Int slot) && inventory.Data.SlotToItem(slot, out item);
    }

    private Vector2 PointerPanelPosition
    {
        get
        {
            // The gamepad's cursor stands for the pointer
            if (GameInput.Mode == InputMode.Pad && padInventory != null) return padInventory.SlotCenter(padSlot);
            Vector2 screen = GameInput.Controls.Inventory.Point.ReadValue<Vector2>();
            return RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
        }
    }
}
