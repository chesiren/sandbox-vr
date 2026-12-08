# Changelog

## 3 December 2026

### s&box 26.12.01

Merged in from Facepunch. What they added:

- **Pips** replace wires, links and handles: hover a pip to name the thing it belongs to, select it for its controls, and drag from an output to an input to wire them together.
- **Workshop maps and saves**: browse and load them from the menu and the editor, and publish asset folders.
- NPCs walk by physics, hits carry their impulse through ragdolls and death, and the physgun suspends their navigation while it holds them.
- The buggy got its final model, and takes crash damage from how hard it is jolted.
- Ropes and balloon strings fall as gibs instead of vanishing.
- Weapon pass: RPG rockets leave the barrel and follow the aim beam, the MP5's grenades were reworked, the M700 scope is aligned and steadier, tracers are shorter.
- The engine chat box replaces the custom one, with scoreboard moderation and Steam profile links.
- Lighter physics, deserialization and dupe loading, and a long pass of hardening on compiled assets.

### VR

- **Pips in VR**: each pip is projected onto a panel in front of your eyes, on the line of sight to its object, and your laser presses its switches and drags wires between ports.
- Builder tiles ship with their material and overlay shader, so they render properly.
- A rocket fired from the hand no longer hits its own launcher.

## 1 December 2026

### s&box 26.11.24

Merged in from Facepunch. What they added:

- Sandbox now ships with s&box itself, Flatgrass included, baked with proper lighting and envmaps.
- Engine NPCs and mounted Source weapons, with navmesh links generated on Sandbox maps.
- A refreshed Sandbox interface: real tabs in the spawn menu, reworked sidebars and tool navigation, and a light and dark mode toggle.
- Face Poser and Finger Poser tools, and characters in the spawn menu.
- New effects, an extensible Effects menu, VHS, Comic Print and One-Bit Dither.
- A pile of new and previously missing props.
- Duplicator cleanup and much faster pastes of big dupes.
- Seat controls, spawn point priority, and bullet traces that ignore triggers and playerclip.

### VR: gunplay rework

- **Gear on your body**: a gun on each hip, ammo on your belt, and the weapons in your inventory stay on you instead of vanishing.
- **Reloading**: a speedloader, a speed strip and a detachable M700 magazine. Rounds thrown out of a revolver's cylinder now clear the gun.
- **Two hands**: the support hand keeps holding when the main hand lets go, and the camera is held with a hand on each side.
- **Guided rockets**: steer an RPG rocket until it hits, toggled with the stick click.
- Muzzle flashes, lasers toggled with the stick click, and guns that spawn loaded and ready to fire.
- Hits register where the shooter saw them, and weapons stay in their holder's hand.
- Recoil settles between shots, so automatic fire stays on target.
- Pick a weapon from the wheel by moving your hand.
- The physgun and toolgun no longer pull a gun out of your hand or a magazine out of a gun.
- Fixed the SG5 bolt slap only working when the gun faced one direction.
- Both menus on one button, push to talk on B.

## 8 November 2026

### Physical guns

Guns you work with your hands instead of a button.

- Every weapon now has a physical version you hold, rack and drop.
- Magazines, clips and loose rounds you load by hand.
- Empty hands for everyone, in VR and on desktop.
- Fixed hits, colliders, the scope and grenade weight on physical weapons.

## 5 November 2026

### First release

Facepunch's Sandbox, played from inside a headset. VR and desktop players share the same
servers.

- **Full body**: arms, legs and fingers follow your controllers, and other players see all of it.
- **Hands**: grab and carry props, and throw them as hard as you swing.
- **Weapons**: held along your controller's aim, with a weapon wheel around your hand, ammo on the gun and a 3x scope you look through.
- **HUD on your wrist**: check your health like a watch, turn your palm up for chat, the kill feed and the scoreboard.
- **Menus in the world**: point and click with a laser, with a keyboard for chat and search, and the spawn menu on your off hand.
- **Tools**: wires drawn in the world, Wire ports picked with the stick, contraption inputs on the controller buttons.
- **Vehicles**: drive and steer from a seat, with the view tipping as the vehicle does.
- **Comfort**: stick, teleport, dash or arm swinging to move, snap or smooth turning, left-handed mode and real crouching, all saved in the VR page of the spawn menu.
- **Haptics** on shots, carrying, using a prop and the laser.
- A death camera that steps out of your body and follows the corpse.
