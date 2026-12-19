using Gum.Wireframe;
using LightsOut.Scripts.Screens.File_menu;

namespace LightsOut.Scripts.Screens.Art_menu;

public class NewGamePage : MainMenu_Pages
{
    public NewGamePage(MainMenu_Screen menu, GraphicalUiElement element) : base(menu, element)
    {
    }

    public override void Update(MenuPointer pointer)
    {
        if (ButtonClicked("NewGameYes", pointer))
        {
            Menu.StartNewGame();
            return; // the page may have changed
        }

        if (ButtonClicked("NewGameBack", pointer))
        {
            Menu.GoHome();
        }
    }
}

public class LoadGamePage : MainMenu_Pages
{
    public LoadGamePage(MainMenu_Screen menu, GraphicalUiElement element) : base(menu, element)
    {
    }

    public override void Update(MenuPointer pointer)
    {
        if (ButtonClicked("LoadGameBack", pointer))
        {
            Menu.GoHome();
        }
    }
}

public class QuitPage : MainMenu_Pages
{
    public QuitPage(MainMenu_Screen menu, GraphicalUiElement element) : base(menu, element)
    {
    }

    public override void Update(MenuPointer pointer)
    {
        if (ButtonClicked("QuitNope", pointer))
        {
            Menu.GoHome();
            return; // the page has changed
        }

        if (ButtonClicked("QuitYes", pointer))
        {
            Menu.QuitGame();
        }
    }
}

// Sfx / Music / Vfx switches and the Back button
public class SettingsPage : MainMenu_Pages
{
    private readonly SettingSwitch[] _switches =
    {
        new SfxSwitch(),
        new MusicSwitch(),
        new VfxSwitch(),
    };

    public SettingsPage(MainMenu_Screen menu, GraphicalUiElement element) : base(menu, element)
    {
    }

    // show the saved state every time the page opens
    public override void Show()
    {
        base.Show();

        foreach (SettingSwitch setting in _switches)
        {
            setting.ShowState(Element);
        }
    }

    public override void Update(MenuPointer pointer)
    {
        foreach (SettingSwitch setting in _switches)
        {
            if (ButtonClicked(setting.ButtonName, pointer))
            {
                setting.Toggle();
                setting.ShowState(Element);
            }
        }

        if (ButtonClicked("SettingsBack", pointer))
        {
            Menu.GoHome();
        }
    }
}

// Base class for one on/off setting
public abstract class SettingSwitch
{
    public string ButtonName { get; }

    protected SettingSwitch(string buttonName)
    {
        ButtonName = buttonName;
    }

    // each child reads and writes its own value in GameSession
    protected abstract bool IsOn { get; set; }

    public void Toggle()
    {
        IsOn = !IsOn;
    }

    // "...Text" is shown when on, "...OffText" is shown when off
    public void ShowState(GraphicalUiElement page)
    {
        GraphicalUiElement onText = page.GetGraphicalUiElementByName(ButtonName + "Text");
        GraphicalUiElement offText = page.GetGraphicalUiElementByName(ButtonName + "OffText");

        if (onText == null || offText == null)
        {
            return;
        }

        onText.Visible = IsOn;
        offText.Visible = !IsOn;
    }
}

public class SfxSwitch : SettingSwitch
{
    public SfxSwitch() : base("SettingsSfx")
    {
    }

    protected override bool IsOn
    {
        get { return GameSession.SfxEnabled; }
        set { GameSession.SfxEnabled = value; }
    }
}

public class MusicSwitch : SettingSwitch
{
    public MusicSwitch() : base("SettingsMusic")
    {
    }

    protected override bool IsOn
    {
        get { return GameSession.MusicEnabled; }
        set { GameSession.MusicEnabled = value; } // MenuMusic fades to silence
    }
}

public class VfxSwitch : SettingSwitch
{
    public VfxSwitch() : base("SettingsVfx")
    {
    }

    protected override bool IsOn
    {
        get { return GameSession.VfxEnabled; }
        set { GameSession.VfxEnabled = value; }
    }
}
