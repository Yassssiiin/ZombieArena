// A weapon hanging on the wall. The first purchase gives the gun; after that it sells ammo for half price.
public class WallBuy : Buyable
{
    public Weapon weapon;  // the matching (hidden) gun model under the player's camera

    bool playerOwnsIt;     // updated every time the prompt is shown

    public override int Cost => playerOwnsIt ? cost / 2 : cost;

    public override string Prompt(PlayerInteract player)
    {
        playerOwnsIt = player.gun.Owns(weapon);
        if (playerOwnsIt && weapon.reserveAmmo == weapon.maxReserve) return $"{weapon.weaponName} ammo is full";
        return playerOwnsIt ? $"[E]  {weapon.weaponName} ammo  -  {Cost}" : $"[E]  Buy {weapon.weaponName}  -  {Cost}";
    }

    public override bool CanBuy(PlayerInteract player)
    {
        if (player.gun.IsReloading) return false; // don't swap guns in the middle of a reload
        return !playerOwnsIt || weapon.reserveAmmo < weapon.maxReserve;
    }

    public override void OnBought(PlayerInteract player)
    {
        if (playerOwnsIt) weapon.FillAmmo();
        else player.gun.GiveWeapon(weapon);
    }
}
