using System;
using System.Collections.Generic;

public class MenuItem
{
    public Func<string> Label;
    public Action Press;
    // Left/right on option rows; null for plain buttons.
    public Action<int> Adjust;
}

public class MenuPage
{
    public string Title;
    public string Body = "";
    public readonly List<MenuItem> Items = new List<MenuItem>();

    public MenuPage Button(string label, Action press)
    {
        Items.Add(new MenuItem { Label = () => label, Press = press });
        return this;
    }

    public MenuPage Toggle(string label, Func<bool> get, Action<bool> set)
    {
        Items.Add(new MenuItem
        {
            Label = () => label + "  " + (get() ? "ON" : "OFF"),
            Press = () => set(!get()),
            Adjust = _ => set(!get())
        });
        return this;
    }
}

/// <summary>
/// Every menu screen. To add one, write a method that returns a MenuPage and
/// open it from a button: .Button("GARAGE", () => GameMenu.Push(Garage()))
/// </summary>
public static class MenuPages
{
    public static MenuPage Main()
    {
        MenuPage page = new MenuPage { Title = "GALACTICA OVERDRIVE" }
            .Button("START RACE", GameFlow.StartRace);
        // Only offered here, so it cannot change in the middle of a timed race.
        page.Items.Add(new MenuItem
        {
            Label = () => "DIFFICULTY  < " + GameSettings.DifficultyNames[GameSettings.Difficulty] + " >",
            Press = () => GameSettings.Difficulty = (GameSettings.Difficulty + 1) % GameSettings.DifficultyNames.Length,
            Adjust = step => GameSettings.Difficulty += step
        });
        return page
            .Button("STORY", GameFlow.WatchStory)
            .Button("BEST TIMES", () => GameMenu.Push(BestTimes()))
            .Button("SETTINGS", () => GameMenu.Push(Settings()))
            .Button("CONTROLS", () => GameMenu.Push(Controls()))
            .Button("CREDITS", () => GameMenu.Push(Credits()))
            .Button("QUIT", () => GameMenu.Push(ConfirmQuit()));
    }

    public static MenuPage Settings()
    {
        MenuPage page = new MenuPage { Title = "SETTINGS" };
        page.Items.Add(new MenuItem
        {
            Label = () => "VOLUME  < " + GameSettings.Volume + " >",
            // Pressing cycles back to silent after the maximum.
            Press = () => GameSettings.Volume = (GameSettings.Volume + 1) % (GameSettings.MaxVolume + 1),
            Adjust = step => GameSettings.Volume += step
        });
        page.Items.Add(new MenuItem
        {
            Label = () => "MUSIC  < " + GameSettings.Music + " >",
            Press = () => GameSettings.Music = (GameSettings.Music + 1) % (GameSettings.MaxVolume + 1),
            Adjust = step => GameSettings.Music += step
        });
        return page
            .Toggle("PIXEL FILTER", () => GameSettings.PixelFilter, value => GameSettings.PixelFilter = value)
            .Toggle("FULLSCREEN", () => GameSettings.Fullscreen, value => GameSettings.Fullscreen = value)
            .Toggle("SCREEN SHAKE", () => GameSettings.ScreenShake, value => GameSettings.ScreenShake = value)
            .Toggle("RADIO CHATTER", () => GameSettings.Radio, value => GameSettings.Radio = value)
            .Button("BACK", GameMenu.Back);
    }

    static MenuPage BestTimes()
    {
        string body = "";
        for (int i = 0; i < GameSettings.DifficultyNames.Length; i++)
            body += GameSettings.DifficultyNames[i] + "    " + RaceRecords.Format(RaceRecords.Best(i)) + "\n\n";
        return new MenuPage { Title = "BEST TIMES", Body = body }.Button("BACK", GameMenu.Back);
    }

    static MenuPage Controls()
    {
        return new MenuPage
        {
            Title = "CONTROLS",
            Body = "DRIVER\n" +
                   "A / D  steer        W / S  speed up, slow down\n" +
                   "LEFT SHIFT  drift   SPACE  Overdrive\n\n" +
                   "SHOOTER\n" +
                   "MOUSE  aim          LEFT CLICK / CTRL  fire\n" +
                   "RIGHT CLICK / TAB  weapon mode\n" +
                   "HOLD MOUSE WHEEL  repair\n\n" +
                   "ESC  pause"
        }.Button("BACK", GameMenu.Back);
    }

    static MenuPage Credits()
    {
        return new MenuPage
        {
            Title = "CREDITS",
            Body = "A PELLIUM STUDIOS GAME\n\n" +
                   "Portraits by Michele 'Buch' Bucelli (CC-BY 3.0)\n" +
                   "opengameart.org/users/buch\n\n" +
                   "Space art by Screaming Brain Studios (CC0)\n\n" +
                   "Press Start 2P by CodeMan38 (OFL)\n" +
                   "VT323 by Peter Hull (OFL)"
        }.Button("BACK", GameMenu.Back);
    }

    static MenuPage ConfirmQuit()
    {
        return new MenuPage { Title = "QUIT GAME?" }
            .Button("NO, KEEP RACING", GameMenu.Back)
            .Button("YES, QUIT", GameFlow.Quit);
    }
}
