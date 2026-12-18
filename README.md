# Zombie Arena

A first-person zombie wave-survival game made in **Unity 6 (URP)** for the CSC 317 Computer Graphics final project.
Survive 5 waves of zombies in a fenced yard at night, armed with a rifle and a flashlight.

## Controls

| Key | Action |
|---|---|
| W A S D | Move |
| Mouse | Look |
| Space | Jump |
| Left click (hold) | Shoot |
| R | Reload |
| F | Flashlight on/off |
| Enter | Restart after win / death |

## Opening the project

1. Install **Unity 6000.7.1f1** and clone this repo (Git LFS is required for textures).
2. The zombie, rifle, first-person arms, zombie animations and arena props come from the Unity Asset Store. Their licence does not allow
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
   ```

   The Built-in props then need their materials switched to URP (Window > Rendering > Render Pipeline Converter > Material Upgrade).
   Or add the packages listed under Credits to your assets on the Asset Store and import them from the Package Manager.
3. Open `Assets/Scenes/Arena.unity` and press Play.

## Scripts (`Assets/Scripts`)

| Script | What it does |
|---|---|
| `PlayerController.cs` | Character-controller movement, mouse look, jump, flashlight toggle |
| `Gun.cs` | Hitscan shooting (raycast from screen centre), fire rate, ammo, reload (code-driven animation: tilt, magazine out/in), recoil, muzzle flash, sparks |
| `Health.cs` | Hit points with damage and death events, shared by the player and zombies |
| `ZombieAI.cs` | NavMesh chase, melee attack on a cooldown, flinches when shot, drives the zombie Animator (walk / attack / hit / death) |
| `WaveManager.cs` | Spawns 5 waves of faster, larger groups; scoring and win check |
| `GameUI.cs` | HUD (wave, score, HP, ammo, FPS), damage overlay, win / death screen |
| `HitFeedback.cs` | Hitmarker around the crosshair (red on a kill) and floating damage numbers projected from the 3D hit point to the screen |
| `ArmIK.cs` | Two-bone inverse kinematics (law of cosines) that moves the left hand onto the magazine during reload |
| `FlickerLight.cs` | Perlin-noise flicker for the broken street lamps |

## Credits

- **Zombie model:** [FREE Zombie Male AAB](https://assetstore.unity.com/packages/3d/characters/humanoids/free-zombie-male-aab-336744) by Studio New Punch (Unity Asset Store EULA)
- **Zombie animations:** [Zombie Monster Animations FREE](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/zombie-monster-animations-free-259680) by Kevin Iglesias (Unity Asset Store EULA)
- **Rifle:** [FPS AKM - Model & Textures](https://assetstore.unity.com/packages/3d/fps-akm-model-textures-63654) by ChamferZone (Unity Asset Store EULA)
- **First-person arms:** [Survivalist character](https://assetstore.unity.com/packages/slug/181470) (FPS gloved arms, recoloured as SWAT gear) (Unity Asset Store EULA)
- **Arena props** (Unity Asset Store EULA): wrecked vans from [Flooded Grounds](https://assetstore.unity.com/packages/slug/48529); rusty car from [Countryside gas station](https://assetstore.unity.com/packages/slug/132485); [Concrete Barriers Pack](https://assetstore.unity.com/packages/slug/401364); oil barrels and crate from [Barrels and Crates PBR](https://assetstore.unity.com/packages/slug/124272); barrier blocks from [Defense Line Vol.3 - Barrier Breaker (FREE)](https://assetstore.unity.com/packages/slug/251803); [PBR Dirty Dumpster](https://assetstore.unity.com/packages/slug/59840)
- **Textures:** Asphalt 02, Brick 4, Green Metal Rust and Weathered Brown Planks from [Poly Haven](https://polyhaven.com) (CC0)
