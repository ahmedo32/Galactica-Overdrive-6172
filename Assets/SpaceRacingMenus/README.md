# Space Racing Menus for Unity

5 separate UIs (each is its own Canvas + prefab):
| UI | Where | Buttons |
|---|---|---|
| UI_MainMenu | MainMenu scene | PLAY, EXIT, sound on/off |
| UI_ExitDialog | MainMenu scene | NO / YES (YES closes the game) |
| UI_GameScreen | Game scene | pause button (empty screen for your race) |
| UI_PauseMenu | Game scene | RESUME, RESTART, QUIT |
| UI_QuitDialog | Game scene | NO / YES (YES goes back to main menu) |

## Setup (2 steps)
1. Drag this `SpaceRacingMenus` folder into your **Assets** folder. Wait for Unity to finish.
2. Top menu bar: **Tools → Space Racing Menus → 1. Create MainMenu + Game scenes (easiest)**.

Press Play. Keys: arrows to move, Enter to select, Esc to pause / go back.

## Using your own race scene
Open your race scene and click **Tools → Space Racing Menus → 3. Add Game screen + Pause + Quit dialog to this scene**.
Then click `UI_MainMenu` in the MainMenu scene and type your race scene's name in **Game Scene**,
and add your race scene in **File → Build Profiles** (Scene List).

## Change things
- Words / colours: click any Title, Label or Hint in the Hierarchy.
- Pictures: replace any PNG in `Sprites/` with your own (same name).
- Blurry sprites? **Tools → Space Racing Menus → Fix sprite import settings**.
