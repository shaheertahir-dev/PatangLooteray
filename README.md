# Patang Looteray

A 3D mobile kite game built in Unity for the Game Development course (CSC495), set during the Basant kite festival.

## Gameplay
- **Level 1 (Bazaar delivery, stealth):** a courtyard surrounded by colourful old-city houses, with a 3-floor haveli and a lift.
  - Each round, red kites appear on some floors. Pick one up, ride the lift to the floor you are told and deliver it before the timer runs out.
  - Earn money for every delivery (speed bonus, combo up to x3, golden kites pay double). Pay off the Rs 2000 target to reach Level 2.
  - **Guards** patrol every floor. If a guard sees you he chases you, and if he catches you it is **game over**.
  - Guards see in a cone in front of them and cannot see through obstacles, so **hide** behind crates, walls, the cart and the water tanks. Your other escapes: outrun them (you are faster), take the lift (guards cannot use it) or throw a stun kite.
  - The ball above a guard's head shows his state: yellow = patrolling, red = chasing, cyan = stunned.
  - Wind gusts make the delivery timer run faster for a few seconds.
- **Level 2:** second level, loaded after you win Level 1.
- Scenes: `MainMenu`, `Level1`, `Level2`.

## Controls (PC testing)
- Move: `W` `A` `S` `D` (left on-screen stick on mobile)
- Look / turn: arrow keys (right on-screen stick on mobile)
- Jump: `Space`
- First / third person view: `V`
- Lift: keys `G`, `1`, `2`
- Deliver: `E` or mouse click
- Throw a stun kite at the nearest guard: `F` (6 second cooldown)
- Start the next round early: `R`

## Requirements
- Unity 6000.5.1f1 (Unity 6.5), URP
- Input System 1.19.0
- AI Navigation (NavMesh) package
- Android build: IL2CPP, ARM64, Landscape Left

## Open the project
1. Clone the repo.
2. In Unity Hub choose **Add project from disk** and select the cloned folder.
3. Open `Assets/Scenes/MainMenu` and press Play.

## Level 1 builder (editor tool)
The obstacles, houses, decorations, lighting and guards in Level 1 were placed by an editor tool:
**Tools > Patang Looteray > Build Level 1** (`Assets/Editor/Level1Builder.cs`).
It also re-bakes the NavMesh. The objects are normal scene objects (under `Level1Decor`), so they can be moved by hand.
Running the tool again rebuilds everything from scratch, which undoes hand changes made to those objects.
The game itself does not need this tool.

## Folders
- `Assets/Scripts`: game scripts (DeliveryManager, EnemyAI, Kite, LiftController, ...)
- `Assets/Editor`: the Level 1 builder tool (not included in the game build)
- `Assets/Materials/Level1`: colours used by the Level 1 scenery
- `Backup`: older versions of scripts, kept outside `Assets` so they are not compiled
