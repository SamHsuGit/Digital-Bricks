using UnityEngine;
using UnityEngine.UI;
using System;

public class UIItemSlot : MonoBehaviour
{

    public bool isLinked = false;
    public bool inHotbar = false;

    public bool isCrafting = false;
    public bool isOutput = false;
    public bool isDestroy = false;
    public bool isInventory = false;

    public ItemSlot itemSlot;
    public Image slotImage;
    public Image slotIcon;
    public Text slotAmount;
    private PlacedBrick placedBrick;

    public bool HasItem
    {
        get
        {
            if (itemSlot == null)
                return false;
            else
                return itemSlot.HasItem;
        }
    }

    public void Link(ItemSlot itemSlot)
    {
        this.itemSlot = itemSlot;
        isLinked = true;
        this.itemSlot.LinkUISlot(this);
        UpdateSlot();
    }

    public void UnLink()
    {
        itemSlot.unLinkUISlot();
        itemSlot = null;
        UpdateSlot();
    }

    public void UpdateSlot()
    {
        if(itemSlot != null && itemSlot.HasItem && itemSlot.stack.isPlacedBrick) // IF PLACEDBRICK
        {
            for (int i = 0; i < World.Instance.placedBricks.Length; i++)
            {
                // if itemslot stringname matches a stringname in world list, return index for sprite and generate sprite (eventually get from imported list of bricknames)
                if (World.Instance.placedBricks[i].name == itemSlot.stack.placedBrickID.ToString())
                    placedBrick = World.Instance.placedBricks[i];
                else if (World.Instance.placedBricks[i].name + ".dat" == itemSlot.stack.placedBrickID.ToString())
                    placedBrick = World.Instance.placedBricks[i];

            }
            slotIcon.sprite = placedBrick.icon;

            string hexValue = World.Instance.blockTypes[itemSlot.stack.id].colorHexValue;
            Color newColor = new Color(255, 255, 255, 255);
            ColorUtility.TryParseHtmlString(hexValue, out newColor);
            slotIcon.color = newColor;
            slotAmount.text = itemSlot.stack.amount.ToString();
            slotIcon.enabled = true;
            slotAmount.enabled = true;
        }
        else if (itemSlot != null && itemSlot.HasItem && itemSlot.stack.id <= World.Instance.blockTypes.Length && itemSlot.stack.id >= 2) // IF VOXEL
        {
            //Debug.Log("stack.id = " + itemSlot.stack.id + " with amount = " + itemSlot.stack.amount.ToString());
            slotIcon.sprite = World.Instance.blockTypes[itemSlot.stack.id].icon;
            slotIcon.color = new Color32(255, 255, 255, 255); // set to white if voxel
            slotAmount.text = itemSlot.stack.amount.ToString();
            slotIcon.enabled = true;
            slotAmount.enabled = true;
        }
        else
            Clear();
    }

    public void Clear()
    {
        slotIcon.sprite = null;
        slotIcon.color = new Color32(255, 255, 255, 255); // reset color to white
        slotAmount.text = "";
        slotIcon.enabled = false;
        slotAmount.enabled = false;
    }

    private void OnDestroy()
    {
        if (itemSlot != null)
            itemSlot.unLinkUISlot();
    }
}

[Serializable]
public class ItemSlot
{
    public ItemStack stack = null;
    private UIItemSlot uiItemSlot = null;

    public bool isCreative;

    public ItemSlot(UIItemSlot uiItemSlot)
    {
        stack = null;
        this.uiItemSlot = uiItemSlot;
        this.uiItemSlot.Link(this);
    }

    public ItemSlot(UIItemSlot uiItemSlot, ItemStack stack)
    {
        this.stack = stack;
        this.uiItemSlot = uiItemSlot;
        this.uiItemSlot.Link(this);
    }

    public void LinkUISlot(UIItemSlot uiSlot)
    {
        uiItemSlot = uiSlot;
    }

    public void unLinkUISlot()
    {
        uiItemSlot = null;
    }

    public void EmptySlot()
    {
        stack = null;
        if (uiItemSlot != null)
            uiItemSlot.UpdateSlot();
    }

    public int Take(int amt)
    {
        if (amt > stack.amount) // if amount request to take is more than whats available in stack
        {
            int _amt = stack.amount;
            //EmptySlot();
            return _amt; // do not change value
        }
        else if (amt <= stack.amount) // if amount request to take is less than or equal to whats available in stack
        {
            stack.amount -= amt; // subtract one from amount
            uiItemSlot.UpdateSlot();
            return amt;
        }
        // else if (stack.amount - amt <= 0) // if removing the amount would result in negative or zero, empty slot completely (causes issue diving by zero?)
        // {
        //     EmptySlot();
        //     return amt;
        // }
        else
            return amt;
    }

    public int Give(int amt)
    {
        stack.amount += amt;
        uiItemSlot.UpdateSlot();
        return amt;
    }

    public ItemStack TakeAll()
    {

        ItemStack handOver = new ItemStack(stack.id, stack.placedBrickID, stack.isPlacedBrick, stack.amount);
        EmptySlot();
        return handOver;

    }

    public void InsertStack(ItemStack stack)
    {
        this.stack = stack;
        uiItemSlot.UpdateSlot();
    }

    public bool HasItem
    {
        get
        {
            if (stack != null)
                return true;
            else
                return false;
        }
    }
}