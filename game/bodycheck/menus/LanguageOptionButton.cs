using Godot;

namespace BodyCheck.Menus;

[GlobalClass]
public partial class LanguageOptionButton : OptionButton
{
    public override void _Ready()
    {
        RemoveItem(0);
        AddItem("English", 1);
    }
}
