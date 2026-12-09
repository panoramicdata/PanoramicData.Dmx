using PanoramicData.Dmx.SoundSwitch;
using System.Reflection;
using System.Text.RegularExpressions;

namespace PanoramicData.Dmx.Test.Core;

/// <summary>
/// Keeps <c>docs/endpoints</c> (one row per packet or sequence sent to a device) in step with the code: every row names
/// real members and real tests, every packet the protocol builds is listed, and every row is filled unless its category
/// is in <c>docs/pending-categories.txt</c>.
/// </summary>
public partial class InventoryTests
{
	private const int DocumentedPackets = 9;
	private const BindingFlags AnyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

	private static readonly string RepoRoot = FindRepoRoot();
	private static readonly List<Row> Rows = ParseRows();
	private static readonly HashSet<string> PendingCategories = ReadPendingCategories();

	public sealed record Row(string File, int Line, string Category, string Packet, string[] Members, string[] Tests)
	{
		public bool IsComplete => Members.Length > 0 && Tests.Length > 0;

		public override string ToString() => $"{File}:{Line} '{Packet}'";
	}

	[Fact]
	public void Docs_HaveEveryDocumentedPacket()
		=> Rows.Select(r => r.Packet).Should().HaveCount(DocumentedPackets).And.OnlyHaveUniqueItems();

	[Fact]
	public void PendingCategories_AreCategoriesInTheDocs()
	{
		var categories = Rows.Select(r => r.Category).ToHashSet(StringComparer.Ordinal);

		AssertNone(PendingCategories.Where(c => !categories.Contains(c)), "every line of docs/pending-categories.txt must name a docs/endpoints file");
	}

	[Fact]
	public void NonPendingCategories_HaveEveryRowImplemented()
		=> AssertNone(
			Rows.Where(r => !PendingCategories.Contains(r.Category) && !r.IsComplete).Select(r => r.ToString()),
			"a category not in docs/pending-categories.txt must fill Protocol member and Test on every row");

	[Fact]
	public void Members_Exist()
		=> AssertNone(
			Rows.SelectMany(r => r.Members.Where(m => !MemberExists(m)).Select(m => $"{r}: {m}")),
			"each Protocol member must be Type.Member of a type in PanoramicData.Dmx");

	[Fact]
	public void Tests_Exist()
	{
		var tests = typeof(InventoryTests).Assembly.GetTypes()
			.SelectMany(t => t.GetMethods().Where(m => m.GetCustomAttributes<FactAttribute>(true).Any()).Select(m => $"{t.Name}.{m.Name}"))
			.ToHashSet(StringComparer.Ordinal);

		AssertNone(Rows.SelectMany(r => r.Tests.Where(t => !tests.Contains(t)).Select(t => $"{r}: {t}")), "each Test must be TestClass.TestMethod of a [Fact] or [Theory] in PanoramicData.Dmx.Test");
	}

	[Fact]
	public void EveryPacketTheProtocolBuilds_IsListed()
	{
		var listed = Rows.SelectMany(r => r.Members).ToHashSet(StringComparer.Ordinal);
		var built = typeof(SoundSwitchProtocol).GetMembers(AnyMember)
			.Where(m => m is PropertyInfo { PropertyType.Name: "Byte[]" } or MethodInfo { IsSpecialName: false, IsPublic: false, IsAssembly: true })
			.Select(m => $"{nameof(SoundSwitchProtocol)}.{m.Name}")
			.ToList();

		built.Should().NotBeEmpty();
		AssertNone(built.Where(b => !listed.Contains(b)), "every packet SoundSwitchProtocol builds must have a row");
	}

	private static bool MemberExists(string qualified)
	{
		var dot = qualified.LastIndexOf('.');
		var type = typeof(DmxUniverse).Assembly.GetTypes().FirstOrDefault(t => t.Name == qualified[..dot]);
		return type?.GetMember(qualified[(dot + 1)..], AnyMember).Length > 0;
	}

	private static void AssertNone(IEnumerable<string> offending, string because)
	{
		var list = offending.ToList();
		list.Should().BeEmpty("{0}; found {1}:{2}{3}", because, list.Count, Environment.NewLine, string.Join(Environment.NewLine, list));
	}

	[GeneratedRegex(@"^\| ([^|`]+?) \|[^|]*\|[^|]*\|([^|]*)\|([^|]*)\|[^|]*\|$")]
	private static partial Regex RowRegex();

	private static List<Row> ParseRows()
	{
		var rows = new List<Row>();
		foreach (var file in Directory.GetFiles(Path.Combine(RepoRoot, "docs", "endpoints"), "*.md").Order(StringComparer.Ordinal))
		{
			var lines = File.ReadAllLines(file);
			for (var i = 0; i < lines.Length; i++)
			{
				if (RowRegex().Match(lines[i].TrimEnd()) is { Success: true } match && match.Groups[1].Value != "Packet")
				{
					rows.Add(new Row(Path.GetFileName(file), i + 1, Path.GetFileNameWithoutExtension(file), match.Groups[1].Value, SplitCell(match.Groups[2].Value), SplitCell(match.Groups[3].Value)));
				}
			}
		}

		return rows;
	}

	private static string[] SplitCell(string cell)
		=> [.. cell.Replace("`", string.Empty, StringComparison.Ordinal).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

	private static HashSet<string> ReadPendingCategories()
		=> [.. File.ReadAllLines(Path.Combine(RepoRoot, "docs", "pending-categories.txt"))
			.Select(l => l.Trim())
			.Where(l => l.Length > 0 && !l.StartsWith('#'))];

	private static string FindRepoRoot()
	{
		var directory = new DirectoryInfo(AppContext.BaseDirectory);
		while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PanoramicData.Dmx.slnx")))
		{
			directory = directory.Parent;
		}

		return directory?.FullName ?? throw new InvalidOperationException("Could not find the repository root (PanoramicData.Dmx.slnx).");
	}
}
