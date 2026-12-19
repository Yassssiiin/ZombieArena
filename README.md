# Zombie Arena

A first-person zombie wave-survival game made in **Unity 6 (URP)** for the CSC 317 Computer Graphics final project.
You start in a walled scrap yard at night with a pistol and a flashlight. Earn points by shooting zombies, spend them on
wall guns, ammo, perks and the warehouse door, survive 10 rounds, then beat the final boss.

## Controls

| Key | Action |
|---|---|
| W A S D | Move |
| Shift (hold) | Sprint |
| Mouse | Look |
| Space | Jump |
| Left click | Shoot (hold it for the SMG and the rifle) |
| R | Reload |
| E | Buy what you are looking at (gun, ammo, perk, door) |
| 1 / 2 or mouse wheel | Switch weapon |
| F | Flashlight on/off |
| Esc | Pause (then Enter resume, R restart, Q quit) |
| Enter | Start / play again after win or death |

## The shop

Every hit gives 10 points and every kill 100. You carry two guns; buying a third replaces the one in your hands.

| Item | Price | Where |
|---|---|---|
| SMG | 1000 | West wall |
| Shotgun | 1500 | East wall |
| Rifle | 2500 | Inside the warehouse |
| Ammo for a wall gun you own | Half its price | Same board (the pistol never runs out) |
| Warehouse door | 1000 | North wall (zombies can then also spawn inside) |
| IRON SKIN: 250 health | 2500 | Inside the warehouse |
| QUICK HANDS: 2x faster reload | 2000 | East wall |
| SWIFT FEET: move 25% faster | 2000 | West wall |

**Demo tip:** to show a late round, select the WaveManager in the scene and raise **Start Wave** (11 = the boss). Set it back to 1 afterwards.

## Opening the project

1. Install **Unity 6000.7.1f1** and clone this repo (Git LFS is required for textures).
2. The zombie, guns, first-person arms, zombie animations and arena props come from the Unity Asset Store. Their licence does not allow
   re-uploading the files, so they are **not in this repo**. Import them (free) with the Unity CLI,
   signed in to any Unity account:

   ```powershell
   unity plugin install assetlibrary --accept-eula
   unity assetlibrary import 29fbcc50-a54e-4529-af4e-0b9ebe402d6b --project . --render-pipeline urp
   unity assetlibrary import 01a1a397-9ab9-7192-a91a-96d78b4af0a5 --project .
   unity assetlibrary import 01a1c324-c0ce-7ad0-8970-3d8519914e15 --project .
   unity assetlibrary import 1b6f0b1d-dfc6-45ac-9749-d918eb7b3ff4 --project .
   # arena props (cars, barriers, barrels, crate, barrier blocks, dumpster)
   unity assetlibrary import 01a1a38d-ec01-7517-a384-ede8590b1cd6 --project . --render-pipeline builtin
   unity assetlibrary import 01a1a38d-ec01-74d4-ae3d-a75b80c308fe --project . --render-pipeline builtin
   unity assetlibrary import 01a12261-3e9e-7614-af76-f5abce898506 --project . --render-pipeline builtin
   unity assetlibrary import 01a1a40c-de2e-7a71-8bfe-c9adeb21c1e4 --project . --render-pipeline urp
   unity assetlibrary import 01a1a40c-de2e-7a78-a22b-cb8b10b54b67 --project . --render-pipeline urp
   unity assetlibrary import 01a1a40c-de2e-7a75-a670-625fe4b3a086 --project . --render-pipeline urp
   unity assetlibrary import 01a1a486-3b8a-7a1f-a45a-49dbf23e6163 --project . --render-pipeline builtin
   unity assetlibrary import 01a1a486-3b8a-7a20-ae59-6f7b152ef7f2 --project . --render-pipeline builtin
   unity assetlibrary import 01a1a486-3b8a-7a22-83ad-3a380b417f53 --project . --render-pipeline builtin
   unity assetlibrary import 01a1a486-3b8a-7a1d-9185-7a543452fcba --project . --render-pipeline builtin
   unity assetlibrary import 01a12257-2ad8-7694-84cb-d02c9d7ac3af --project . --render-pipeline urp
   unity assetlibrary import 01a1a436-f035-7693-b165-9ef0a50a1e09 --project . --render-pipeline builtin
   # pistol, shotgun, SMG, perk machine, warehouse shelf
   unity assetlibrary import 01a1a394-7ae9-758e-849a-ea0f915e42f2 --project . --render-pipeline builtin
   unity assetlibrary import 01a1a481-edc9-7805-8545-b387b52c1cc5 --project . --render-pipeline builtin
   unity assetlibrary import 01a1228b-c5af-703d-b5de-efba2d5ea0f4 --project . --render-pipeline builtin
   unity assetlibrary import 01a12261-3e9e-7637-9101-62074e512a0b --project . --render-pipeline builtin
   unity assetlibrary import 01a0ee38-097c-776f-8167-c9cf918b6f67 --project . --render-pipeline builtin
   ```

   The Built-in props then need their materials switched to URP (Window > Rendering > Render Pipeline Converter > Material Upgrade).
   Or add the packages listed under Credits to your assets on the Asset Store and import them from the Package Manager.
3. Open `Assets/Scenes/Arena.unity` and press Play.

## Scripts (`Assets/Scripts`)

| Script | What it does |
|---|---|
| `PlayerController.cs` | Character-controller movement, sprint (with wider field of view), mouse look, jump, flashlight toggle |
| `Gun.cs` | Carries and switches two weapons; hitscan shooting (raycast from screen centre), shotgun spread, double damage for headshots, ammo, reload (code-driven animation: tilt, magazine out/in), recoil, muzzle flash, sparks |
| `Weapon.cs` | The numbers of one gun: damage, pellets, fire rate, ammo, reload time, hand positions |
| `Buyable.cs` | Base class of everything that costs points |
| `PlayerInteract.cs` | Finds the item in front of the player, shows its price, buys it with E |
| `WallBuy.cs` | Gun on a wall; sells its ammo once you own it |
| `PerkMachine.cs` | Permanent upgrade: health, reload or speed |
| `BuyableDoor.cs` | Rolls the warehouse shutter up, opens the path and adds the spawn points inside |
| `Health.cs` | Hit points with damage, healing and death events, shared by the player, zombies and boss; the player slowly heals after 5 s without a hit |
| `ZombieAI.cs` | Climbs out of the ground, NavMesh chase, melee attack on a cooldown, flinches when shot, drives the zombie Animator (walk / attack / hit / death) |
| `WaveManager.cs` | 10 rounds that grow in size, speed and health, then the boss fight; zombie types, medkit drops, points and score, win check |
| `BossSlam.cs` | The boss's attacks: a ground slam with a ring to jump over, and a charge; faster with double slams below half health |
| `GameUI.cs` | HUD (round, points, weapon, ammo, HP, perks, boss bar, FPS), damage overlay, win / death screen |
| `HitFeedback.cs` | Hitmarker around the crosshair (red on a kill) and floating damage numbers projected from the 3D hit point to the screen |
| `ArmIK.cs` | Two-bone inverse kinematics (law of cosines) that moves the left hand onto the magazine during reload |
| `FlickerLight.cs` | Perlin-noise flicker for the broken street lamps |
| `GameMenu.cs` | Start menu and pause menu |
| `PlayerSounds.cs` | Footsteps (by distance walked) and hurt sound |
| `ZombieEffects.cs` | Zombie voice, tint and the dissolve after death (drives the shader) |
| `HealthPickup.cs` | Spinning medkit that heals 30 HP |

**Own shader:** `Assets/Shaders/Zombie.shader` (HLSL): per-pixel Blinn-Phong lighting, normal mapping, glowing eyes, noise dissolve.

## Credits

- **Zombie model:** [FREE Zombie Male AAB](https://assetstore.unity.com/packages/3d/characters/humanoids/free-zombie-male-aab-336744) by Studio New Punch (Unity Asset Store EULA)
- **Zombie animations:** [Zombie Monster Animations FREE](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/zombie-monster-animations-free-259680) by Kevin Iglesias (Unity Asset Store EULA)
- **Rifle:** [FPS AKM - Model & Textures](https://assetstore.unity.com/packages/3d/fps-akm-model-textures-63654) by ChamferZone (Unity Asset Store EULA)
- **Other guns** (Unity Asset Store EULA): pistol from [Pistol 92](https://assetstore.unity.com/packages/slug/175490), shotgun from [Police Equipment](https://assetstore.unity.com/packages/slug/212088), SMG from [Low Poly SMG Weapon Pack 2](https://assetstore.unity.com/packages/slug/297198)
- **First-person arms:** [Survivalist character](https://assetstore.unity.com/packages/slug/181470) (FPS gloved arms, recoloured as SWAT gear) (Unity Asset Store EULA)
- **Arena props** (Unity Asset Store EULA): wrecked vans from [Flooded Grounds](https://assetstore.unity.com/packages/slug/48529); rusty car and perk machine from [Countryside gas station](https://assetstore.unity.com/packages/slug/132485); [Concrete Barriers Pack](https://assetstore.unity.com/packages/slug/401364); oil barrels and crate from [Barrels and Crates PBR](https://assetstore.unity.com/packages/slug/124272); barrier blocks from [Defense Line Vol.3 - Barrier Breaker (FREE)](https://assetstore.unity.com/packages/slug/251803); [PBR Dirty Dumpster](https://assetstore.unity.com/packages/slug/59840); warehouse shelves from [POLYGON - Zombie Pack](https://assetstore.unity.com/packages/slug/81953)
- **Textures:** Asphalt 02, Brick 4, Green Metal Rust and Weathered Brown Planks from [Poly Haven](https://polyhaven.com) (CC0)
- **Night sky:** [Moonlit Golf](https://polyhaven.com/a/moonlit_golf) HDRI from Poly Haven (CC0)
- **Sounds** (all CC0, from OpenGameArt): all four gunshots (AR-15, Walther PPQ, Mossberg, PPSh) from [The Free Firearm Sound Library](https://opengameart.org/content/the-free-firearm-sound-library) by Ben Jaszczak, Brian Nelson, Kevin Heras and Matthew Nanney (shortened and levelled), [reload](https://opengameart.org/content/gun-reload-sounds) by SpringySpringo, [zombie noises](https://opengameart.org/content/zombie-noises-and-moans) by ianzazz, [undead moans](https://opengameart.org/content/undead-moans) by AntumDeluge, [zombie pain](https://opengameart.org/content/zombie-pain) by Vinrax, [crickets](https://opengameart.org/content/crickets-ambient-noise-loopable) by Wolfgang_ (Ted Kerr), [pickup](https://opengameart.org/content/item-pickup-key) by Musheran, [footsteps](https://opengameart.org/content/fantozzis-footsteps-grasssand-stone) by Fantozzi, [dirt, hit, shutter and boss slam sounds](https://opengameart.org/content/100-cc0-sfx-2) by rubberduck
