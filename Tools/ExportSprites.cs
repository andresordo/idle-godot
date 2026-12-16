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
var temp = Directory.CreateTempSubdirectory("aseprite-");
try
{
	var png = Path.Combine(temp.FullName, "sheet.png");
	var sheet = ExportSheet(source, "--merge-duplicates", "--sheet-type", "packed", "--sheet", png, "--list-tags");
	var isStatic = sheet.Frames.Length == 1 && sheet.Meta.FrameTags.Length == 0;
	var library = isStatic ? null : BuildLibrary(sheet);
	File.Copy(png, Path.ChangeExtension(source, ".png"), true);
	if (library != null)
		File.WriteAllText(Path.ChangeExtension(source, ".tres"), library);
	Console.WriteLine($"{Path.GetFileName(source)}: {sheet.Meta.FrameTags.Length} animations, {sheet.Frames.Length} frames, {sheet.Frames.Select(f => f.Frame).Distinct().Count()} unique images.");
	return 0;
}
finally
{
	temp.Delete(true);
}

Sheet ExportSheet(params string[] arguments)
{
	var json = Path.Combine(temp.FullName, Path.GetRandomFileName() + ".json");
	var aseprite = Environment.GetEnvironmentVariable("ASEPRITE")
		?? (OperatingSystem.IsMacOS() ? "/Applications/Aseprite.app/Contents/MacOS/aseprite" : "aseprite");
	var start = new ProcessStartInfo(aseprite) { ArgumentList = { "-b" } };
	foreach (var argument in arguments)
		start.ArgumentList.Add(argument);
	start.ArgumentList.Add("--format");
	start.ArgumentList.Add("json-array");
	start.ArgumentList.Add("--data");
	start.ArgumentList.Add(json);
	using var export = Process.Start(start) ?? throw new InvalidOperationException("Could not start Aseprite.");
	export.WaitForExit();
	if (export.ExitCode != 0 || !File.Exists(json))
		throw new InvalidOperationException("Aseprite export failed.");

	return JsonSerializer.Deserialize(File.ReadAllText(json), AsepriteJson.Default.Sheet)
		?? throw new InvalidDataException("Missing sprite sheet data.");
}

string BuildLibrary(Sheet sheet)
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

		var frames = sheet.Frames[tag.From..(tag.To + 1)];
		var id = $"Animation_{entries.Count}";
		entries.Add($"&\"{tag.Name}\": SubResource(\"{id}\")");
		library.AppendLine($$"""

			[sub_resource type="Animation" id="{{id}}"]
			resource_name = "{{tag.Name}}"
			length = {{Seconds(frames.Sum(frame => (long)frame.Duration))}}
			loop_mode = 1
			""");
		AppendTrack(library, 0, "Sprite2D:region_rect", frames, frame =>
		{
			var region = frame.Frame;
			return $"Rect2({region.X}, {region.Y}, {region.W}, {region.H})";
		});

		if (Path.GetFileName(source) == "Player.aseprite" && tag.Name == "Chop")
		{
			var hand = ExportSheet("--layer", "Right hand", "--tag", tag.Name, source, "--trim", "--ignore-empty").Frames;
			if (!hand.Select(f => f.Duration).SequenceEqual(frames.Select(f => f.Duration)))
				throw new InvalidDataException("The Right hand layer must have a drawing for every Chop frame.");
			AppendTrack(library, 1, "Sprite2D/HeldTool:position", hand, frame =>
			{
				var bounds = frame.SpriteSourceSize;
				return $"Vector2({bounds.X + bounds.W / 2}, {bounds.Y})";
			});
		}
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
record Metadata(Tag[] FrameTags);
record Tag(string Name, int From, int To, string Direction);
record FrameData(Region Frame, Region SpriteSourceSize, int Duration);
record Region(int X, int Y, int W, int H);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Sheet))]
partial class AsepriteJson : JsonSerializerContext
{
}
