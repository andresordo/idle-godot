using Godot;

namespace Idle.UI;

public partial class MenuBar : TextureRect
{
	public override void _Ready()
	{
		var toolbelt = GetNode<TextureButton>("%Toolbelt");
		var panel = GetNode<MenuBackdrop>("%ToolbeltPanel");
		panel.Visible = toolbelt.ButtonPressed;
		toolbelt.Toggled += pressed => panel.Visible = pressed;
	}
}
