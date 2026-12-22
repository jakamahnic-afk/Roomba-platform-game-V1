# Roomba - The Great Clean-Up

A full-screen 2D platform game for Windows. Five levels, five bosses, four bonus stages, one small vacuum cleaner.

## Play

Run `build.bat` once, then double-click `RoombaCleanUp.exe`. Nothing needs installing.

## Controls

| Keyboard | Joypad | Action |
|---|---|---|
| Left / Right | D-pad | Drive |
| Up | A (only jumps while playing) | Jump (hold for higher); later double jump and hover |
| Down | D-pad down | Drop through thin shelves; hold on the floor for turbo suction |
| Space | B | Shoot |
| Enter | X (A in menus and story scenes) | Pick up, use, pull switches, press number tiles |
| Esc | START | Pause |

## Goal

Vacuum every speck in a level to open the boss door, then beat the boss to earn an upgrade.
When the dust bin is full, empty it at a home base (ENTER). There are three per level, and driving past one sets a checkpoint.
Purple grime is stuck fast: stand on it and hold Down (turbo suction) until it comes off. It fills the bin four times as much as a speck.
Cobwebs must be shot; stains need the water shots or a mop-over from level 4 on.
Quitting in the middle of a level restarts that level next time.

| Level | Place | Boss | Upgrade afterwards |
|---|---|---|---|
| 1 | Living Room | King Dust Bunny | Brush Kit |
| 2 | Kitchen | Chef Gloop | Turbo Jets (double jump) |
| 3 | Bathroom & Laundry | The Hairball | Hydro Tank (water shots) |
| 4 | Garage | Queen Webster | Hover Core (hover, triple shot) |
| 5 | Attic | The Dust Overlord | |

Bonus stages (between the levels, can be skipped from the pause menu):

| After level | Bonus stage | What you do |
|---|---|---|
| 1 | Popcorn Catch | Catch falling popcorn, dodge the chewing gum |
| 2 | Hallway Dash | Auto-runner: jump and double jump over the clutter |
| 3 | Bubble Sums | Shoot bubbles whose numbers add up to the target |
| 4 | Inside the Walls | Top-down maze in the dark: find 5 fuses, avoid spiders |

Number locks: press Enter on the tiles (1 to 5) until the right count of numbers adds up to the target.
Each level has one lock on a door and one on a bonus chest, plus three golden socks to find.

## Scores

Every run is logged to `scores.csv` next to the exe (one row per run, with the score of each level and bonus stage).
The title screen offers "Continue" for an unfinished run, and "High scores" lists the best runs.

## Build

Run `build.bat`. It uses the C# compiler that ships with Windows (.NET Framework 4), so nothing needs installing.

Developer switches (build as a console program to see the output):

- `--validate [level]` - a bot plays the levels with the real physics and checks everything is reachable
- `--bosstest` - checks every boss can be beaten
- `--minitest` - plays the bonus stages to the end and checks the maze
- `--screenshots <folder>` - renders the screens to PNG files
- `--smoke <report file>` - opens full screen for a few seconds and writes a report
