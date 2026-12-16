using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public int space;
    public List<Item> items = new List<Item>();

    public delegate void OnItemChanged();
    public OnItemChanged onItemChangedCallback;

    /// <summary>
    /// Determines whether [item] can be added to this Inventory
    /// </summary>
    /// <param name="item">The item to check</param>
    /// <param name="amount">The number of [item]s to be added</param>
    /// <returns>True if it can be added, False if it cannot</returns>
    public virtual bool IsAddable(Item item, int amount)
    {
        if (item.isDefaultItem) return true;

        // If Item is in inventory AND is stackable
        Item itemInInventory = items.Find(x => x.name == item.name);
        if (itemInInventory != null && itemInInventory.isStackable) return true;
        // If Inventory has not reached maximum capacity
        if (items.Count < space) return true;

        Debug.Log("Not enough room.");
        return false;
    }
    public virtual bool Add(Item item, int amount)
    {
        if (!item.isDefaultItem)
        {
            if (!IsAddable(item, amount)) return false;

            Item copyItem = Instantiate(item);
            copyItem.amount = amount;
            
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].name == item.name && item.isStackable)
                {
                    items[i].amount += amount;
                    
                    if (onItemChangedCallback != null)
                        onItemChangedCallback.Invoke();
                        
                    return true;
                }
            }

            items.Add(copyItem);

            if (onItemChangedCallback != null)
                onItemChangedCallback.Invoke();
        }

        return true;
    }

    public virtual void Remove(Item item)
    {
        items.Remove(item);
        
        if (onItemChangedCallback != null)
            onItemChangedCallback.Invoke();
    }
    /// <summary>
    /// Removes [amount] amount of [item] from inventory
    /// </summary>
    /// <param name="item">The item to remove</param>
    /// <param name="amount">The number to remove</param>
    public virtual void Remove(Item item, int amount)
    {
        Item removeItem = items.Find(x => x == item);
        // Cannot find the Item to remove
        if (removeItem == null) return;

        removeItem.amount -= amount;
        if (removeItem.amount <= 0) Remove(removeItem);

        onItemChangedCallback?.Invoke();
    }

    public virtual void Drop(Item item)
    {
        GameObject player = GameObject.FindWithTag("Player");

        if (player != null & item.prefab != null)
        {
            Debug.Log("Dropping item?");
            Vector3 dropPos = player.transform.position + player.transform.forward * 1.5f;
            Instantiate(item.prefab, dropPos, Quaternion.identity);
        }

        item.amount -= 1;

        if (item.amount <= 0)
        {
            Remove(item);
        }
        else
        {
            onItemChangedCallback?.Invoke();
        }
    }
    /// <summary>
    /// Determines the sum of all item values in this inventory
    /// </summary>
    /// <returns>Returns the total value as an Integer</returns>
    public int GetTotalValue()
    {
        int totalValue = 0;
        foreach (Item currItem in items) totalValue += currItem.value * currItem.amount;

        return totalValue;
    }
    public virtual void Clear()
    {
        items.Clear();
        
        if (onItemChangedCallback != null)
            onItemChangedCallback.Invoke();
    }
}
