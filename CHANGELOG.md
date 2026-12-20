# Changelog

## 20 December 2026

### s&box 17 December build

Merged in from Facepunch. What they added:

- **Physgun** moves and rotates the way it does in Garry's Mod, and the host approves every grab. Interaction prompts hide while you hold something, and unfreezing does nothing when nothing is frozen.
- **Builder**: blocks follow your aim for height and no longer go flat while you draw them, their mass scales with their size, their names show their shape and size, and a new option welds them to props.
- **Duplicator**: dupes load in the background, other players see a preview while only the host gets the whole dupe, and a paste counts towards your limits before it's sent.
- **Limits** per player show under World, with a dropdown to pick the player. The cleanup menu's player list stays up to date, and cleanup no longer takes back weapons you dropped and picked up again.
- The light tool switches between point lights and spotlights, and volumetric fog gets a working world icon and settings you can edit with the select tool.
- Spawn menu search covers the whole tab and every spawnlist, not just the open category.
- Fists work in third person and can't be dropped, and melee reach in third person is measured from your eyes.
- NPCs find their way around Hammer maps again, with navmeshes generated automatically.
- Tooltips follow the colour theme and are easier to read, and resource items are darker in light mode.
- The avatar editor applies your latest pick once its preview loads and zooms out to the full avatar from any clothing category. Game sounds fade out and stay silent behind the loading screen.
- Lighter on performance: the scoreboard only updates while it's open, the HUD glow fits in one small texture and network snapshots allocate much less.
- Fixes: dropped weapons show their owner to other players, and joining players no longer cause PlayerData errors.

### VR

- The new physgun works from your hand: it aims and throws where your hand points, and still buzzes when you grab, drop or throw.
- Health, armour and ammo still show on their headset panel with Facepunch's new HUD.

## 17 December 2026

### s&box 15 December build

Merged in from Facepunch. What they added:

- **Photo Mode** replaces free cam: it opens on N by default, with reworked controls and camera settings and a three-point lighting rig.
- **NPCs** sit in chairs and drive vehicles, with a new Driver NPC that walks to the nearest vehicle and drives it around. A dead NPC stays as its own ragdoll for everyone.
- **Contraptions**: inputs choose between their creator and the driver, seats can allow weapons, held inputs let go when the driver gets out, the wheel tool shows which way a wheel spins, the weld tool's reload detaches wheels, rope slack works, balloon ropes curve smoothly and the buggy can do burnouts.
- The snap grid gets a snapped ring, centred cells, centre lines and edge snapping, and the duplicator copies welded objects properly.
- **Explosions** push as hard as they hurt, throw ragdolls harder up close, and debris no longer stops bullets. A kill by a physgun punt or drop counts for the player who did it.
- New particle effects in the emitter tool (water splashes, sparks, flames, smoke, blood), sparks from the inflator, and freeze effects in your physgun's colour.
- Weapons dip and tilt when you jump and land, pistols are held in both hands, and the pistol's last round kicks like the others.
- Skeletons and zombies wear clothes, clothing that doesn't fit is greyed out, the avatar editor opens from the main menu, and Breen is updated.
- **Multiplayer**: the map changes without leaving the game, you can join servers on another revision with their missing files synced to you, Garry's Mod style limits apply (none for the host), and dedicated servers take up to 128 players.
- Addon presets like Garry's Mod, addons listed while in game, mounts on the spawn menu's first tab, and Source 2 games' models, materials and animations can be mounted.
- Faster loading: resources load in the background, mounts index faster, and Flatgrass's baked terrain saves about two seconds.
- Fixes: the physgun no longer stutters and picks up and punts other players, your player model no longer vanishes in third person, glass on clothes is no longer black, and a carried prop drops when it's destroyed.

### VR

- **Chat is back**: messages show on a panel just above your watch, the keyboard types into it, and the back of the watch has its chat button again.
- **Voice chat**: your microphone is always open, with a mute button on the back of the watch. Undo moves to B, which no longer holds push to talk.
- **Tool gun in the inspect menu**: it stays in your hand and works on the world around the menu, which only takes the trigger while your laser is on it. The tools sit on the left, with a smaller object card beside them only once you pick something.
- Picking a tool takes the tool gun out of its pouch, the picked tool stays when the inspect menu opens, and the tool gun keeps working with the spawn menu open.
- The tool hints sit above the tool gun's screen, turn with it, and are twice the size, and its aim line reaches all the way to what it aims at.
- **Pips** sit just in front of their object, so both eyes see them on it: nearer ones are bigger, your laser ends on a pip with a dot, and controls are easier to hit and stand out when you aim at them.
- Mounted weapons sit in your hand and aim where it points, without the flat view model or the HUD painted on the screen.
- Nameplates turn to face you, and the scoreboard's text, rows and avatars are sized to read in the headset.
- The keyboard and the back of the watch get their look back, and the headset panels follow the theme's colours.
- The theme and pin buttons show on the spawn tabs too, and the mount button stays centred under its message.

## 10 December 2026

### s&box 26.12.08

Merged in from Facepunch. What they added:

- **Context menu**: rebuilt for Sandbox, with a breakability option on props. The old signal menus are gone, since pips do their job now.
- **More pips**: mid pips that delay or invert a signal, and an object's children grouped under its pip.
- You spawn with a pistol, and no longer keep the weapons from your last game.
- **Vehicles**: tyre slip and a rear-wheel handbrake, wheels driven in the air, less snagging on obstacles, and getting out of a seat no longer launches or kills you in multiplayer.
- NPCs patrol by default instead of standing at their post, and no longer walk at a crawl.
- A tintable alien player model and new clothing items.
- The physgun handles ragdolls better, the gravity gun punts with an effect, weapons ease from deploy into aim, and the Face Poser works on players.
- Free cam handles like Garry's Mod, with roll and a reset key.
- Mute any other player from their player card.
- New depth of field and bloom, a refreshed damage indicator, new props, an updated Flatgrass, and lights that reach up to 10000 units.
- Fixes: noclipping players no longer bump props for everyone else or take fall damage, the material and colour tools no longer paint a vehicle's driver, and a physgun holding you no longer lets you sit down.
- Network updates go out at 60 Hz, and scripts, addons and the game load faster.

### VR

- **Tools step aside**: with the tool gun in its pouch or a menu open, its grids, placement previews and outlines leave the world, and the tool info above your hand hides.
- A weapon in its pouch no longer shows an aim line or dot.
- The menu lasers no longer draw over the spawn menu when they pass behind it.
- Other players no longer see you without a head.
- Players joining a VR host no longer get the host's HUD floating in front of its head.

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
