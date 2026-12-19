using UnityEngine;

// Base class for everything the player can buy by looking at it and pressing E: wall weapons,
// perk machines and the warehouse door. "abstract" means it is only a template: each child class
// fills in its own prompt, price and effect, and PlayerInteract.cs can treat them all the same way.
public abstract class Buyable : MonoBehaviour
{
    public int cost = 1000;
    public AudioClip buySound;

    public virtual int Cost => cost;                       // children may change the price (cheaper ammo)
    public virtual bool CanBuy(PlayerInteract player) => true;
    public abstract string Prompt(PlayerInteract player);  // text on the HUD; empty = show nothing
    public abstract void OnBought(PlayerInteract player);  // what the player gets
}
