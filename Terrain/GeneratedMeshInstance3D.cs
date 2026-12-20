using Godot;

[Tool]
public partial class GeneratedMeshInstance3D : MeshInstance3D
{
	public override void _ValidateProperty(Godot.Collections.Dictionary property)
	{
		if (property["name"].AsStringName() == PropertyName.Mesh)
			property["usage"] = (int)PropertyUsageFlags.None;
	}
}
