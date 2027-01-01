using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DragAndDropHandler : MonoBehaviour {

    [SerializeField] private UIItemSlot cursorSlot = null;
    private ItemSlot cursorItemSlot;

    [SerializeField] private GraphicRaycaster m_Raycaster = null;
    private PointerEventData m_PointerEventData;
    [SerializeField] private EventSystem m_EventSystem = null;

    public Controller controller;

    public Inventory inventory;

    public Crafting crafting;
    public int cursorSlotPlacedBlockName;
    public bool cursorSlotIsPlacedBlock;
    public byte cursorSlotBlockID;

    private UIItemSlot[] slotArray;

    private void Start()
    {
        cursorItemSlot = new ItemSlot(cursorSlot);
    }

    private void Update()
    {
        if(controller.inventoryUIMode == 0) // do not do if not in any inventory
            return;

        cursorSlot.transform.position = Input.mousePosition;

        // cache input
        bool clickedLMB = Input.GetMouseButtonDown(0);
        bool clickedRMB = Input.GetMouseButtonDown(1);

        if(clickedLMB || clickedRMB)
            SaveSystem.SaveWorldDataToFile(World.Instance.worldData, controller.world); // save inventory if clicked in inventory to preserve stack states between saves

        if (!controller.inputHandler.sprint && clickedLMB) // left mouse click
        {
            UIItemSlot slot = CheckForSlot();

            if(slot != null && slot.isOutput && cursorSlot.itemSlot.HasItem) // can only interact with output slot if not holding item
                return;

            HandleLeftClickSlot(slot);

            // if(crafting.AllCraftingSlotsEmpty())
            //     crafting.outputSlot.itemSlot.EmptySlot();
            if(slot != null && (slot.isCrafting || slot.isOutput))
                crafting.CheckCraftingSlots(controller.inventoryUIMode);
        }
        else if(controller.inputHandler.sprint && clickedLMB) // shift + left mouse click
        {
            UIItemSlot slot = CheckForSlot();

            if(slot != null && slot.isOutput && cursorSlot.itemSlot.HasItem) // can only interact with output slot if not holding item
                return;

            HandleStackQuickMove(slot);

            // if(crafting.AllCraftingSlotsEmpty())
            //     crafting.outputSlot.itemSlot.EmptySlot();
            if(slot != null && (slot.isCrafting || slot.isOutput))
                crafting.CheckCraftingSlots(controller.inventoryUIMode);
        }
        else if (clickedRMB)// || controller.inputHandler.use) // if right clicked or holding use (buggy)
        {
            UIItemSlot slot = CheckForSlot();

            if(slot != null && slot.isOutput && cursorSlot.itemSlot.HasItem) // can only interact with output slot if not holding item
                return;

            HandleRightClickSlot(slot);
            
            // if(crafting.AllCraftingSlotsEmpty())
            //     crafting.outputSlot.itemSlot.EmptySlot();
            if(slot != null && (slot.isCrafting || slot.isOutput))
                crafting.CheckCraftingSlots(controller.inventoryUIMode);
        }
    }

    public void OnInventory() // toggle bool to track state
    {
        if(controller.inventoryUIMode == 0)
            return;

        inventory.gameObject.SetActive(true);

        // turn all menus off
        for(int i = 0; i < crafting.uiMenus.Length; i++)
            crafting.uiMenus[i].SetActive(false);
        inventory.ShowChestInventory(false);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        
        // ui visibilities
        switch(controller.inventoryUIMode)
        {
            case 1: // 2x2 crafting
                {
                    crafting.uiMenus[0].SetActive(true); // show output slot
                    crafting.uiMenus[1].SetActive(true); // (2x2 crafting slot)
                    crafting.uiMenus[4].SetActive(true); // show destroy slot
                    break;
                }
            case 2: // 3x3 crafting table
                {
                    crafting.uiMenus[0].SetActive(true); // show output slot
                    crafting.uiMenus[2].SetActive(true); // (3x3 crafting slot)
                    crafting.uiMenus[4].SetActive(true); // show destroy slot
                    break;
                }
            case 3: // furnace
                {
                    crafting.uiMenus[0].SetActive(true); // show output slot
                    crafting.uiMenus[3].SetActive(true); // (show processing slot)
                    crafting.uiMenus[4].SetActive(true); // show destroy slot
                    break;
                }
            case 4: // unused (destroy slot)
                {

                    break;
                }
            case 5: // chest
                {
                    inventory.ShowChestInventory(true);
                    OpenChest();
                    break;
                }
        }
    }

    private void OpenChest()
    {
        // populate chest with items from save file via save system
        Vector3 pos = controller.removePos.transform.position;
        Vector3Int posInt = new Vector3Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y), Mathf.FloorToInt(pos.z));
        if(SaveSystem.LoadChest(World.Instance.worldData, posInt) == null)
            return;

        // set inventory of chest, but clears blocks placed
        int[] chestStats = SaveSystem.LoadChest(World.Instance.worldData, posInt);
        int _startPos = 0;
        int _types = 2;
        for(int i = _startPos; i < inventory.inventorySlotsChest.Length * _types; i += _types)
        {
            int _slotIndex = (i - _startPos) / _types;
            byte id = (byte)chestStats[i];
            int qty = chestStats[i + 1];
            ItemStack stack = new ItemStack(id, 0, false, qty);
            inventory.inventorySlotsChest[_slotIndex].itemSlot.InsertStack(stack);
        }
    }

    public void CloseChest(Vector3 pos)
    {
        Vector3Int posInt = new Vector3Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y), Mathf.FloorToInt(pos.z));

        // save chest inventory to file via save system
        int[] chestStats = new int[inventory.inventorySlotsChest.Length * 2];

        int _startPos = 0;
        int _types = 2;
        for(int i = _startPos; i < inventory.inventorySlotsChest.Length * _types; i += _types)
        {
            int _slotIndex = (i - _startPos) / _types;
            if(inventory.inventorySlotsChest[_slotIndex].HasItem)
            {
                chestStats[i] = inventory.inventorySlotsChest[_slotIndex].itemSlot.stack.id;
                chestStats[i + 1] = inventory.inventorySlotsChest[_slotIndex].itemSlot.stack.amount;
            }
        }

        SaveSystem.SaveChest(World.Instance.worldData, posInt, chestStats);
    }

    public void ReturnToGame()
    {
        if(controller.inventoryUIMode != 0) // do not do if already not inventory mode
            return;

        // clear crafting
        if(crafting.outputSlot.itemSlot != null)
            crafting.outputSlot.itemSlot.EmptySlot();

        // move all items from crafting slots to inventory
        foreach(UIItemSlot slot in crafting.craft2x2Slots)
        {
            if(slot != null && slot.itemSlot != null && slot.itemSlot.HasItem)
                HandleStackQuickMove(slot); // tries to move items to inventory
        }
        foreach(UIItemSlot slot in crafting.craft3x3Slots)
        {
            if(slot != null && slot.itemSlot != null && slot.itemSlot.HasItem)
                HandleStackQuickMove(slot); // tries to move items to inventory
        }

        // if holding item, store in inventory before exiting the menu
        if(cursorSlot != null && cursorSlot.itemSlot != null && cursorSlot.itemSlot.HasItem)
        {
            HandleStackQuickMove(cursorSlot);
            cursorSlot.itemSlot.EmptySlot();
        }

        // hide all crafting slots (output slots, 2x2 crafting, 3x3 crafting, furnace)
        for(int i = 0; i < crafting.uiMenus.Length; i++)
            crafting.uiMenus[i].SetActive(false);

        CloseChest(controller.chestPos); // save chest at last chest Position

        inventory.gameObject.SetActive(false);
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    public void MoveStackToSlot(UIItemSlot src, UIItemSlot dest)
    {
        if(src.itemSlot.HasItem && !dest.itemSlot.HasItem)
        {
            ItemStack stack = src.itemSlot.stack;
            dest.itemSlot.InsertStack(stack);
            src.itemSlot.EmptySlot();
        }
    }

    private void HandleRightClickSlot(UIItemSlot clickedSlot)
    {
        if(clickedSlot == null)
            return;

        if (clickedSlot != null && clickedSlot.isDestroy)
        {
            crafting.RightClickedDestroySlot(cursorSlot);
            return;
        }

        // if right clicked empty slot and holding items
        if (cursorSlot.itemSlot.HasItem && !clickedSlot.HasItem) 
        {
            // drop 1 item into slot and subtract one from stack
            cursorSlot.itemSlot.Take(1);
            ItemStack newStack = new ItemStack(cursorSlot.itemSlot.stack.id, cursorSlot.itemSlot.stack.placedBrickID, cursorSlot.itemSlot.stack.isPlacedBrick, 1);
            clickedSlot.itemSlot.InsertStack(newStack);
            if(cursorSlot.itemSlot.stack.amount <= 0)
                cursorSlot.itemSlot.EmptySlot();
            controller.audioSourcePlayer.clip = controller.audioClips[1]; // placedown
            controller.audioSourcePlayer.Play();
        }
        // if right clicked stack of items with more than 1 item
        else if (!cursorSlot.itemSlot.HasItem && clickedSlot.HasItem && clickedSlot.itemSlot.stack.amount > 1)
        {
            int originalAmount = clickedSlot.itemSlot.stack.amount;
            int amount = Mathf.CeilToInt(clickedSlot.itemSlot.stack.amount / 2f); // try and divide by 2
            int makeUpAmount = 0;
            if((clickedSlot.itemSlot.stack.amount % 2) != 0) // if not divisible by 2 (e.g. 3)
                makeUpAmount = 1; // take away a little extra to not give extra blocks
            clickedSlot.itemSlot.Take(originalAmount - amount + makeUpAmount);
            ItemStack newStack = new ItemStack(clickedSlot.itemSlot.stack.id, clickedSlot.itemSlot.stack.placedBrickID, clickedSlot.itemSlot.stack.isPlacedBrick, amount);
            cursorSlot.itemSlot.InsertStack(newStack);
            controller.audioSourcePlayer.clip = controller.audioClips[0]; // pickup
            controller.audioSourcePlayer.Play();
        }
        // right clicking a slot with item while holding item
        else if (cursorSlot.itemSlot.HasItem && clickedSlot.HasItem)
        {
            ItemStack cursorStack = cursorSlot.itemSlot.stack;
            ItemStack clickedStack = clickedSlot.itemSlot.stack;
            // try and add one of the blocks to destination slot if blockIDs and placedBrickIDs match, do not do if would put over the maximum
            if(cursorStack.id == clickedStack.id && cursorStack.placedBrickID == clickedStack.placedBrickID && clickedStack.amount + 1 <= World.Instance.blockTypes[clickedStack.id].blockProperties.stackMax)
            {
                cursorSlot.itemSlot.Take(1); // drop off only one item
                clickedSlot.itemSlot.Give(1);
                if(cursorSlot.itemSlot.HasItem && cursorSlot.itemSlot.stack.amount <= 0)
                    cursorSlot.itemSlot.EmptySlot();
                controller.audioSourcePlayer.clip = controller.audioClips[1]; // placedown
                controller.audioSourcePlayer.Play();
            }
        }

        // // trigger event that checks crafting slots to convert item (put at end bc need to deposit block first before checking to craft)
        // if(clickedSlot != null && clickedSlot.isCrafting)
        //     crafting.CheckCraftingSlots(controller.inventoryUIMode);
    }

    private void HandleStackQuickMove(UIItemSlot clickedSlot)
    {
        if(clickedSlot == null)
            return;

        if(!clickedSlot.HasItem)
            return;

        controller.audioSourcePlayer.clip = controller.audioClips[0]; // pickup
        controller.audioSourcePlayer.Play();
        controller.audioSourcePlayer.clip = controller.audioClips[1]; // placedown
        controller.audioSourcePlayer.Play();

        // // trigger event that checks crafting slots to convert item (commented out, cannot quick move into crafting slots)
        // if(clickedSlot.isOutput)
        //     crafting.CheckCraftingSlots(controller.inventoryUIMode);

        if (clickedSlot != null && clickedSlot.HasItem && clickedSlot.isOutput)
            crafting.ClickedOutputSlot();
        
        ItemStack clickedStack = clickedSlot.itemSlot.stack;

        if(clickedSlot.isInventory || clickedSlot.isOutput)
            slotArray = controller.toolbar.slots; // move to hotbar
        else
            slotArray = inventory.inventorySlots; // assumes move to inventory otherwise
        
        // move entire stack to first empty slot in inventory slots (If no available space found, do nothing)
        for(int i = 0; i < slotArray.Length; i++)
        {
            int stackMax = World.Instance.blockTypes[clickedStack.id].blockProperties.stackMax; // cache stack max value

            // INSERT STACK if the inventory slot does not have a stack
            if(!slotArray[i].itemSlot.HasItem)
            {
                slotArray[i].itemSlot.InsertStack(clickedStack); // insert the stack at this position
                clickedSlot.itemSlot.EmptySlot(); // empty slot
                return;
            }
            // STACK ITEMS only if blockIDs and placedBrickIDs match
            else if (slotArray[i].itemSlot.stack.id == clickedStack.id && slotArray[i].itemSlot.stack.placedBrickID == clickedStack.placedBrickID)
            {
                if(slotArray[i].itemSlot.stack.amount == stackMax) // if # of items already meets stack limit
                {
                    // do nothing, go to next slot, this slot is full
                }
                // if adding the items would not exceed the stack limit
                else if(slotArray[i].itemSlot.stack.amount + clickedStack.amount <= stackMax)
                {
                    slotArray[i].itemSlot.Give(clickedStack.amount); // add to stack
                    clickedSlot.itemSlot.EmptySlot(); // empty slot
                    return;
                }
                else // IF STACK WOULD OVERFLOW and adding the items would exceed stack limit, max slot and loop again to next slot[i] with reduced clicked stack amount
                {
                    //calculate how many would take to max out stack
                    int numberItemsTillFull = stackMax - slotArray[i].itemSlot.stack.amount;

                    // subtract the number of items would take to fill inventory slot and loop again recursively to next slot
                    clickedSlot.itemSlot.stack.amount -= numberItemsTillFull; 
                    clickedSlot.UpdateSlot();

                     // max out this slot and insert the stack
                    ItemStack stack = new ItemStack(clickedStack.id, clickedStack.placedBrickID, clickedStack.isPlacedBrick, stackMax);
                    slotArray[i].itemSlot.InsertStack(stack);
                }
            }
        }
        // if(clickedSlot.itemSlot.HasItem) // if no open slots found, do not move or drop items
        // {
        //     controller.toolbar.DropItemFromSlot(clickedSlot.itemSlot);
        //     clickedSlot.itemSlot.EmptySlot();
        // }
    }

    private void HandleLeftClickSlot (UIItemSlot clickedSlot)
    {
        if(clickedSlot != null && clickedSlot.HasItem && clickedSlot.isOutput)
            crafting.ClickedOutputSlot();

        if (clickedSlot != null && clickedSlot.isDestroy)
            crafting.ClickedDestroySlot(cursorSlot);

        // if clicked air while holding block
        // disabled for placedBricks until placedBrick meshes can be drawn for drops
        if (clickedSlot == null && cursorSlot.HasItem && !cursorSlot.itemSlot.stack.isPlacedBrick) 
        {
            byte blockID = cursorSlot.itemSlot.stack.id;
            for(int i = 0; i <= cursorSlot.itemSlot.stack.amount - 1; i++)
                controller.toolbar.SpawnObject(blockID); // spawn blocks repeatedly for each qty in stack
            cursorSlot.itemSlot.EmptySlot(); // empty cursor slot
        }
        else if (clickedSlot == null || clickedSlot.itemSlot == null)
            return;

        if (clickedSlot!= null && !cursorSlot.HasItem && !clickedSlot.HasItem) // if no items to move then exit
            return;

        if (clickedSlot != null && clickedSlot.itemSlot.isCreative) // not used???
        {
            cursorItemSlot.EmptySlot();
            cursorItemSlot.InsertStack(clickedSlot.itemSlot.stack);
        }

        if (clickedSlot != null && !cursorSlot.HasItem && clickedSlot.HasItem) // pickup stack
        {
            cursorItemSlot.InsertStack(clickedSlot.itemSlot.TakeAll());
            controller.audioSourcePlayer.clip = controller.audioClips[0]; // pickup
            controller.audioSourcePlayer.Play();
            return;
        }

        if (clickedSlot != null && cursorSlot.HasItem && !clickedSlot.HasItem) // if holding item and empty slot, put items in empty slot
        {
            clickedSlot.itemSlot.InsertStack(cursorItemSlot.TakeAll());
            controller.audioSourcePlayer.clip = controller.audioClips[1]; // placedown
            controller.audioSourcePlayer.Play();
            return;
        }

        if (clickedSlot != null && cursorSlot.HasItem && clickedSlot.HasItem) // if holding item and slot has item, drop stack into slot
        {
            // if (cursorSlot.itemSlot.stack.id != clickedSlot.itemSlot.stack.id) // if items do not match, swap item stacks
            // {
            //     ItemStack oldCursorSlot = cursorSlot.itemSlot.TakeAll();
            //     ItemStack oldSlot = clickedSlot.itemSlot.TakeAll();

            //     clickedSlot.itemSlot.InsertStack(oldCursorSlot);
            //     cursorSlot.itemSlot.InsertStack(oldSlot);
            // }

            // if blockIDs and placedBrickIDs match, then try and add up items in clicked slot to stack maximum, otherwise switch items
            if (cursorSlot.itemSlot.stack.id == clickedSlot.itemSlot.stack.id && cursorSlot.itemSlot.stack.placedBrickID == clickedSlot.itemSlot.stack.placedBrickID)
            {
                int stackMax = World.Instance.blockTypes[clickedSlot.itemSlot.stack.id].blockProperties.stackMax; // cache max stack value for clicked slot

                if(cursorSlot.itemSlot.stack.amount > stackMax - clickedSlot.itemSlot.stack.amount) // if adding would put over max
                {
                    int difference = stackMax - clickedSlot.itemSlot.stack.amount; // save how many are left
                    clickedSlot.itemSlot.stack.amount = stackMax; // max out clicked slot
                    cursorSlot.itemSlot.stack.amount -= difference; // reduce cursor slot by difference

                    // force text values to update
                    clickedSlot.UpdateSlot();
                    cursorSlot.UpdateSlot();
                }
                else // else just add the items to the stack normally
                {
                    clickedSlot.itemSlot.Give(cursorSlot.itemSlot.stack.amount);
                    cursorSlot.itemSlot.EmptySlot();
                }
                // catch check for cursor slot has amount zero or less, just remove all items
                if(cursorSlot.itemSlot.HasItem && cursorSlot.itemSlot.stack.amount <= 0)
                    cursorSlot.itemSlot.EmptySlot();

                controller.audioSourcePlayer.clip = controller.audioClips[1]; // placedown
                controller.audioSourcePlayer.Play();
            }
            else // switch cursor and clicked slot items if blockID does not match
            {
                ItemStack stackTemp = cursorSlot.itemSlot.stack; // cache stack in cursor slot to be overridden
                cursorSlot.itemSlot.stack = clickedSlot.itemSlot.stack; // override cursor slot stack with clicked slot stack
                clickedSlot.itemSlot.stack = stackTemp; // override clicked slot with cached stack

                // update sprite images
                clickedSlot.UpdateSlot();
                cursorSlot.UpdateSlot();
            }
        }

        // // trigger event that checks crafting slots to convert item  (put at end bc need to deposit block first before checking to craft)
        // if(clickedSlot != null && clickedSlot.isCrafting)
        //     crafting.CheckCraftingSlots(controller.inventoryUIMode);
    }

    private UIItemSlot CheckForSlot () {

        m_PointerEventData = new PointerEventData(m_EventSystem);
        m_PointerEventData.position = Input.mousePosition;

        List<RaycastResult> results = new List<RaycastResult>();
        m_Raycaster.Raycast(m_PointerEventData, results);

        foreach (RaycastResult result in results)
        {
            //Debug.Log("found object " + result.gameObject.name + " of tag: " + result.gameObject.tag);
            if (result.gameObject.tag == "UIItemSlot")
            {
                UIItemSlot returnSlot = result.gameObject.GetComponent<UIItemSlot>(); // destroy slot returning null?
                if ( returnSlot != null && returnSlot.itemSlot.HasItem)
                {
                    cursorSlotIsPlacedBlock = returnSlot.itemSlot.stack.isPlacedBrick;
                    cursorSlotPlacedBlockName = returnSlot.itemSlot.stack.placedBrickID;
                    cursorSlotBlockID = returnSlot.itemSlot.stack.id;
                }
                return returnSlot;
            }
        }
        return null;
    }
}