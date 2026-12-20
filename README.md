# Patang Looteray

A 3D mobile kite game built in Unity for the Game Development course (CSC495).

## Gameplay
- **Level 1 (Bazaar delivery):** red kites appear in a 3-floor haveli. Pick one up, ride the lift to the right floor and deliver it before the timer runs out. A rival AI competes for the same kites.
- **Level 2:** second level, loaded after you win Level 1.
- Scenes: `MainMenu`, `Level1`, `Level2`.

## Controls (PC testing)
- Move and look: keyboard and mouse (on-screen sticks on mobile)
- Lift: keys `G`, `1`, `2`
- Deliver: `E` or mouse click
- Throw a stun kite at the rival: `F`

## Requirements
- Unity 6000.5.1f1 (Unity 6.5), URP
- Input System 1.19.0
- Android build: IL2CPP, ARM64, Landscape Left

## Open the project
1. Clone the repo.
2. In Unity Hub choose **Add project from disk** and select the cloned folder.
3. Open `Assets/Scenes/MainMenu` and press Play.

## Folders
- `Assets/Scripts`: game scripts (DeliveryManager, RivalAI, Kite, LiftController, ...)
- `Backup`: older versions of scripts, kept outside `Assets` so they are not compiled
