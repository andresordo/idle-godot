using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

if (args.Length != 1 || !File.Exists(args[0]) || !args[0].EndsWith(".aseprite", StringComparison.OrdinalIgnoreCase))
{
	Console.Error.WriteLine("Usage: dotnet run --file Tools/ExportSprites.cs -- <source.aseprite>");
	return 1;
}

var source = Path.GetFullPath(args[0]);
string[] bodyLayers = ["Left hand", "Left leg", "Right leg", "Body", "Right hand", "Head"];
var temp = Directory.CreateTempSubdirectory("aseprite-");
try
{
	var png = Path.Combine(temp.FullName, "sheet.png");
	var sheet = ExportSheet(png);
	var mode = sheet.Meta.Layers.FirstOrDefault(layer => layer.Name == "Head")?.Data;
	var humanoid = mode is "Humanoid" or "Appearance";
	if (!humanoid && sheet.Meta.Layers.Any(layer =>
			bodyLayers.Contains(layer.Name) && layer.Cels?.Any(cel => !string.IsNullOrEmpty(cel.Data)) == true))
		throw new InvalidDataException("Set Head layer user data to Humanoid or Appearance for a sprite with named poses.");

	var atlas = humanoid ? ExportSheet(png, "--split-layers", "--filename-format", "{layer}", "--trim") : sheet;
	var parts = humanoid ? ReadParts(atlas, sheet.Frames.Length) : null;
	var appearance = parts == null ? null : BuildAppearance(parts);
	var isStatic = !humanoid && sheet.Frames.Length == 1 && sheet.Meta.FrameTags.Length == 0;
	var library = isStatic || mode == "Appearance" ? null : BuildLibrary(sheet, parts);
	File.Copy(png, Path.ChangeExtension(source, ".png"), true);
	if (library != null)
		File.WriteAllText(Path.ChangeExtension(source, ".tres"), library);
	if (appearance != null)
		File.WriteAllText(Path.ChangeExtension(source, null) + "Appearance.tres", appearance);
	var animations = library == null ? 0 : sheet.Meta.FrameTags.Length;
	var uniqueImages = atlas.Frames.Select(f => f.Frame).Distinct().Count();
	Console.WriteLine($"{Path.GetFileName(source)}: {animations} animations, {sheet.Frames.Length} frames, {uniqueImages} unique images.");
	return 0;
}
finally
{
	temp.Delete(true);
}

Sheet ExportSheet(string png, params string[] options)
{
	var json = Path.Combine(temp.FullName, Path.GetRandomFileName() + ".json");
	var aseprite = Environment.GetEnvironmentVariable("ASEPRITE")
		?? (OperatingSystem.IsMacOS() ? "/Applications/Aseprite.app/Contents/MacOS/aseprite" : "aseprite");
	var start = new ProcessStartInfo(aseprite) { ArgumentList = { "-b" } };
	string[] arguments =
	[
		.. options, source, "--merge-duplicates", "--sheet-type", "packed", "--sheet", png,
		"--list-tags", "--list-layers", "--format", "json-array", "--data", json
	];
	foreach (var argument in arguments)
		start.ArgumentList.Add(argument);
	using var export = Process.Start(start) ?? throw new InvalidOperationException("Could not start Aseprite.");
	export.WaitForExit();
	if (export.ExitCode != 0 || !File.Exists(json))
		throw new InvalidOperationException("Aseprite export failed.");

	return JsonSerializer.Deserialize(File.ReadAllText(json), AsepriteJson.Default.Sheet)
		?? throw new InvalidDataException("Missing sprite sheet data.");
}

Dictionary<string, FrameData[]> ReadParts(Sheet atlas, int frameCount)
{
	var parts = new Dictionary<string, FrameData[]>();
	var layers = atlas.Meta.Layers;
	if (!layers.Take(bodyLayers.Length).Select(layer => layer.Name).SequenceEqual(bodyLayers))
		throw new InvalidDataException($"Expected humanoid layers in order: {string.Join(", ", bodyLayers)}.");

	foreach (var layer in layers)
	{
		var frames = atlas.Frames.Where(frame => frame.Filename == layer.Name).ToArray();
		if (frames.Length != frameCount || frames.Any(frame => frame.Frame.W == 0 || frame.Frame.H == 0))
			throw new InvalidDataException($"Expected one drawing per frame on '{layer.Name}'.");

		var part = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(layer.Name).Replace(" ", "");
		if (!parts.TryAdd(part, frames))
			throw new InvalidDataException($"Duplicate humanoid part '{part}'.");
		if (layer.Name is "Beard" or "Helmet")
			continue;
		if (!bodyLayers.Contains(layer.Name))
			throw new InvalidDataException($"Unexpected humanoid layer '{layer.Name}'.");

		var cels = (layer.Cels ?? []).ToDictionary(cel => cel.Frame);
		for (var i = 0; i < frames.Length; i++)
		{
			if (!cels.TryGetValue(i, out var cel) || string.IsNullOrEmpty(cel.Data) || cel.Data.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
				throw new InvalidDataException($"Set a pose name in cel user data on '{layer.Name}', frame {i + 1}. Use letters, numbers and underscores.");
			if (cel.ZIndex < 0 || (cel.ZIndex > 0 && part is not ("LeftHand" or "RightHand")))
				throw new InvalidDataException($"Unsupported z-index on '{layer.Name}', frame {i + 1}.");
			frames[i] = frames[i] with { Pose = $"{part}.{cel.Data}", ZIndex = cel.ZIndex };
		}
	}
	return parts;
}

string BuildAppearance(Dictionary<string, FrameData[]> parts)
{
	var directory = new FileInfo(source).Directory;
	while (directory != null && !File.Exists(Path.Combine(directory.FullName, "project.godot")))
		directory = directory.Parent;
	if (directory == null)
		throw new InvalidDataException("Export humanoid sprites inside a Godot project.");
	var png = Path.GetRelativePath(directory.FullName, Path.ChangeExtension(source, ".png")).Replace('\\', '/');
	var resource = new StringBuilder($$"""
		[gd_resource type="Resource" format=3]

		[ext_resource type="Script" path="res://World/HumanoidAppearance.cs" id="1_script"]
		[ext_resource type="Texture2D" path="res://{{png}}" id="2_atlas"]

		""");
	var attachments = new StringBuilder();
	var regions = new Dictionary<string, Region>();
	foreach (var (part, frames) in parts)
	{
		if (part is "Beard" or "Helmet")
		{
			var placements = frames.Zip(parts["Head"], (item, head) => (
				item.Frame,
				X: item.SpriteSourceSize.X - head.SpriteSourceSize.X,
				Y: item.SpriteSourceSize.Y - head.SpriteSourceSize.Y
			)).Distinct().ToArray();
			if (placements.Length != 1)
				throw new InvalidDataException($"'{part}' must use one drawing at a fixed offset from Head.");
			var (region, x, y) = placements[0];
			resource.AppendLine($$"""

				[sub_resource type="AtlasTexture" id="{{part}}"]
				atlas = ExtResource("2_atlas")
				region = {{region}}
				""");
			attachments.AppendLine($"{part} = SubResource(\"{part}\")");
			attachments.AppendLine($"{part}Offset = Vector2i({x}, {y})");
			continue;
		}

		foreach (var frame in frames)
		{
			if (!regions.TryAdd(frame.Pose, frame.Frame) && regions[frame.Pose] != frame.Frame)
				throw new InvalidDataException($"Pose '{frame.Pose}' must refer to a single drawing.");
		}
	}

	resource.AppendLine("""

		[resource]
		script = ExtResource("1_script")
		Atlas = ExtResource("2_atlas")
		Regions = Dictionary[String, Rect2]({
		""");
	resource.AppendLine(string.Join(",\n", regions.Select(pair => $"\"{pair.Key}\": {pair.Value}")));
	resource.AppendLine("})");
	resource.Append(attachments);
	return resource.ToString().ReplaceLineEndings("\n");
}

static string BuildLibrary(Sheet sheet, Dictionary<string, FrameData[]>? parts)
{
	if (sheet.Meta.FrameTags is not { Length: > 0 })
		throw new InvalidDataException("Add an animation tag in Aseprite before exporting.");

	var library = new StringBuilder("[gd_resource type=\"AnimationLibrary\" format=3]\n");
	var entries = new List<string>();
	var names = new HashSet<string>();
	foreach (var tag in sheet.Meta.FrameTags)
	{
		if (string.IsNullOrWhiteSpace(tag.Name) || tag.Name.IndexOfAny(['/', ':', ',', '[', ']', '\\', '"', '\n', '\r']) >= 0 || !names.Add(tag.Name))
			throw new InvalidDataException($"Invalid or duplicate Godot animation name '{tag.Name}'.");
		if (tag.Direction != "forward")
			throw new InvalidDataException($"Set the Aseprite tag '{tag.Name}' to forward playback.");
		if (tag.Repeat is not (null or "1"))
			throw new InvalidDataException($"Set the Aseprite tag '{tag.Name}' to play once or loop indefinitely.");

		var frames = sheet.Frames[tag.From..(tag.To + 1)];
		var id = $"Animation_{entries.Count}";
		entries.Add($"&\"{tag.Name}\": SubResource(\"{id}\")");
		library.AppendLine($$"""

			[sub_resource type="Animation" id="{{id}}"]
			resource_name = "{{tag.Name}}"
			length = {{Seconds(frames.Sum(frame => (long)frame.Duration))}}
			loop_mode = {{(tag.Repeat == "1" ? 0 : 1)}}
			""");
		if (parts == null)
		{
			AppendTrack(library, 0, "Sprite2D:region_rect", frames, frame => frame.Frame.ToString());
			continue;
		}

		var track = 0;
		var requiredPoses = new HashSet<string>();
		foreach (var (part, drawings) in parts)
		{
			if (part is "Beard" or "Helmet")
				continue;
			var poses = drawings[tag.From..(tag.To + 1)];
			foreach (var pose in poses)
				requiredPoses.Add(pose.Pose);
			AppendTrack(library, track++, $"{part}:position", poses, f => $"Vector2({f.SpriteSourceSize.X}, {f.SpriteSourceSize.Y})");
			AppendTrack(library, track++, $"{part}:Pose", poses, f => $"\"{f.Pose}\"");
			if (part is "LeftHand" or "RightHand")
				AppendTrack(library, track++, $"{part}:z_index", poses, f => f.ZIndex > 0 ? "1" : "0");
			if (part == "RightHand")
				AppendTrack(library, track++, "RightHand/HeldTool:position", poses, f => $"Vector2({f.SpriteSourceSize.W / 2}, 0)");
		}
		library.AppendLine($"metadata/poses = PackedStringArray(\"{string.Join("\", \"", requiredPoses)}\")");
	}

	library.AppendLine("\n[resource]\n_data = {");
	library.AppendLine(string.Join(",\n", entries));
	library.AppendLine("}");
	return library.ToString().ReplaceLineEndings("\n");
}

static void AppendTrack(StringBuilder library, int index, string path, FrameData[] frames, Func<FrameData, string> getValue)
{
	var times = new List<string>();
	var values = new List<string>();
	var elapsed = 0L;
	foreach (var frame in frames)
	{
		var value = getValue(frame);
		if (value != values.LastOrDefault())
		{
			times.Add(Seconds(elapsed));
			values.Add(value);
		}
		elapsed += frame.Duration;
	}

	library.AppendLine($$"""
		tracks/{{index}}/type = "value"
		tracks/{{index}}/path = NodePath("{{path}}")
		tracks/{{index}}/interp = 0
		tracks/{{index}}/keys = {
		"times": PackedFloat32Array({{string.Join(", ", times)}}),
		"transitions": PackedFloat32Array({{string.Join(", ", Enumerable.Repeat(1, times.Count))}}),
		"update": 1,
		"values": [{{string.Join(", ", values)}}]
		}
		""");
}

static string Seconds(long milliseconds) => (milliseconds / 1000m).ToString("0.###", CultureInfo.InvariantCulture);

record Sheet(FrameData[] Frames, Metadata Meta);
record Metadata(Tag[] FrameTags, Layer[] Layers);
record Layer(string Name, string? Data, Cel[]? Cels);
record Cel(int Frame, string? Data, int ZIndex);
record Tag(string Name, int From, int To, string Direction, string? Repeat);
record FrameData(string Filename, Region Frame, Region SpriteSourceSize, int Duration)
{
	public string Pose { get; init; } = "";
	public int ZIndex { get; init; }
}
record Region(int X, int Y, int W, int H)
{
	public override string ToString() => $"Rect2({X}, {Y}, {W}, {H})";
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Sheet))]
partial class AsepriteJson : JsonSerializerContext
{
}
