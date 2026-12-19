using UnityEngine;

// A machine that sells one permanent upgrade. Each perk can be bought once per game.
public class PerkMachine : Buyable
{
    public enum Perk { IronSkin, QuickHands, SwiftFeet }

    public Perk perk;
    public string perkName = "IRON SKIN";
    public string description = "250 health";
    public Color color = Color.red;       // of its name on the HUD

    bool sold;

    public override string Prompt(PlayerInteract player)
    {
        return sold ? $"{perkName} is active" : $"[E]  {perkName}: {description}  -  {cost}";
    }

    public override bool CanBuy(PlayerInteract player) => !sold;

    public override void OnBought(PlayerInteract player)
    {
        sold = true;
        player.gameUI.ShowPerk(perkName, color);

        switch (perk)
        {
            case Perk.IronSkin:   player.health.SetMaxHealth(250f); break;          // from 100, and heals fully
            case Perk.QuickHands: player.gun.reloadTimeMultiplier = 0.5f; break;    // reload in half the time
            case Perk.SwiftFeet:  player.controller.speedMultiplier = 1.25f; break; // walk and sprint 25% faster
        }
    }
}
