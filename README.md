# Roomba - The Great Clean-Up

A full-screen 2D platform game for Windows. Five levels, five bosses, four bonus stages, one small vacuum cleaner.

![Title screen with the Roomba, a dust bunny and the main menu](screenshots/title.png)

![Level 1, the living room: the Roomba next to a purple grime blob that holds up a goo wall](screenshots/living-room.png)

## Get it and play

You need 64-bit Windows 10 or 11. Nothing to install.

**Just want to play?** [Download RoombaCleanUp.exe](https://github.com/jakamahnic-afk/Roomba-platform-game-V1/releases/latest/download/RoombaCleanUp.exe),
put it in a folder of its own (scores are saved next to it) and double-click it.
It is not code-signed, so Windows may say "Windows protected your PC": choose **More info**, then **Run anyway**.

**Or build it yourself.** The C# compiler that builds the game is part of Windows.

1. Get the code: `git clone https://github.com/jakamahnic-afk/Roomba-platform-game-V1.git`,
   or on GitHub choose **Code > Download ZIP** and extract it (git is not needed for this).
2. In that folder, double-click `build.bat`. It creates `RoombaCleanUp.exe`.
   If you downloaded the ZIP, Windows may first ask you to confirm that you want to run it.
3. Double-click `RoombaCleanUp.exe`.

If no exe appears, open Command Prompt in the folder and run `build.bat` there, so the error stays on screen.
Close the game before building again.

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
Purple grime holds up a goo wall that closes the way. Stand on the blob and hold Down (turbo suction) until it comes off and the wall melts. It takes 20 places in the dust bin.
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
Solving a chest's lock opens it; drive back to it and press Enter to pick up the treasure (1000 points and a full battery).

## Scores

Every run is logged to `scores.csv` next to the exe (one row per run, with the score of each level and bonus stage).
The title screen offers "Continue" for an unfinished run, and "High scores" lists the best runs.

## For developers

The game is built by `build.bat` from the files in `src\` (C# 5, .NET Framework 4), with `roomba.ico` as the exe icon.
`tools\MakeIcon.cs` draws the icon; its header says how to redraw it.
The test switches need a console build so their output shows. In Command Prompt, in the project folder:

```bat
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /platform:x64 /optimize+ /out:RoombaTest.exe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\*.cs
.\RoombaTest.exe --minitest
```

- `--validate [level]` - a bot plays the levels with the real physics and checks everything is reachable (takes several minutes)
- `--bosstest` - checks every boss can be beaten
- `--minitest` - plays the bonus stages to the end and checks the maze
- `--screenshots <folder>` - renders the screens to PNG files
- `--smoke <report file>` - opens full screen for a few seconds and writes a report
