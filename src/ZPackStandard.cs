global using System.Xml.Linq;

using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Schema;

namespace ZPackDotNet;

/// <summary>
/// Provides constants and methods facilitating ZPack specification compliance.
/// </summary>
public static partial class ZPackStandard {
	/// <summary>
	/// The file extension for ZPack files.
	/// </summary>
	public const string Extension = "zpack";

	/// <summary>
	/// The path of the manifest relative to the root of the archive.
	/// </summary>
	public const string ManifestPath = "manifest.xml";

	/// <summary>
	/// The path of the assets folder relative to the root of the archive.
	/// </summary>
	public const string AssetsPath = "assets/";

	/// <summary>
	/// Createa a schema set with the ZPack schema as a base.
	/// </summary>
	/// <returns>A new <see cref="XmlSchemaSet"/>.</returns>
	public static XmlSchemaSet GetSchemaSet() {
		XmlSchemaSet ret = new();
		ret.Add(Schema);
		return ret;
	}

	internal static XmlSchema Schema { get; }
	internal static XmlSchemaSet SchemaSet { get; }

	static ZPackStandard() {
		using Stream stream = Helpers.LibraryAssembly.GetManifestResourceStream("ZPackDotNet.zpack.xsd")
			?? throw new FileNotFoundException("missing library schema: zpack.xsd");

		using XmlReader reader = XmlReader.Create(stream);
		SchemaSet = new();

		Schema = XmlSchema.Read(reader, null) ?? throw new InvalidOperationException("Unable to parse library schema: zpack.xsd");

		SchemaSet.Add(Schema);
		SchemaSet.Compile();
	}

	/// <summary>
	/// The URI used as the official ZPack namespace.
	/// </summary>
	public const string NamespaceUri = "https://alttpr.com/zpack";

	/// <summary>
	/// A namespace object representing the official namespace.
	/// </summary>
	public static readonly XNamespace Namespace = NamespaceUri;

	internal static readonly XName ZPack = Namespace + "zpack";
	internal static readonly XName ZPack_Version = "version";

	internal static readonly XName Contents = Namespace + "contents";
	internal static readonly XName Contents_File = Namespace + "file";
	internal static readonly XName Contents_Hex = Namespace + "hex";
	internal static readonly XName Contents_Text = Namespace + "text";
	internal static readonly XName Contents_Choice = Namespace + "choice";
	internal static readonly XName Contents_Group = Namespace + "group";
	internal static readonly XName Contents_GroupChoice = Namespace + "groupChoice";

	internal static readonly XName Meta = Namespace + "meta";
	internal static readonly XName Meta_Name = Namespace + "name";
	internal static readonly XName Meta_Author = Namespace + "author";
	internal static readonly XName Meta_Version = Namespace + "version";
	internal static readonly XName Meta_Game = Namespace + "game";
	internal static readonly XName Meta_Properties = Namespace + "properties";

	internal static readonly XName Payload_Name = "name";
	internal static readonly XName Payload_Target = "target";
	internal static readonly XName Payload_Author = "author";
	internal static readonly XName Payload_Version = "version";

	[GeneratedRegex(
		@"^[Vv]?[0-9]+(\.[0-9]+){0,3}(-[a-zA-Z0-9.-]*[a-zA-Z0-9])?(\+[a-zA-Z0-9.-]*[a-zA-Z0-9])?$",
		options: RegexOptions.ExplicitCapture)]
	private static partial Regex VersionRegex();
	
	/// <summary>
	/// Tests a given string for being a valid version string compliant with the ZPack specification.
	/// </summary>
	/// <param name="versionText">The string to test.</param>
	/// <returns><see langword="true"/> if the string is valid; otherwise, <see langword="false"/>.</returns>
	public static bool IsValidVersionString(ReadOnlySpan<char> versionText) {
		return VersionRegex().IsMatch(versionText);
	}

	[GeneratedRegex(
		@"^(\.{1,2}([^./\s]|[^./][^/]*[^\s/])|(\.{3,}|[^./\s])([^/]*[^\s/])?)(/(\.{1,2}([^./\s]|[^./][^/]*[^\s/])|(\.{3,}|[^./\s])([^/]*[^\s/])?))*$",
		options: RegexOptions.ExplicitCapture
	)]
	private static partial Regex IsValidFileBase();

	internal static string InvalidVersioningString(string? versionText) {
		return $"Invalid versioning string: {versionText}";
	}

	[GeneratedRegex(@"[\\:|?*\p{C}<>""]")]
	private static partial Regex ContainsIllegalCharacters();

	[StackTraceHidden]
	internal static void ThrowIfInvalidAssetPath(string assetPath) {
		if (!IsValidAssetPath(assetPath)) {
			ZPackException.Throw($"Invalid assets path: {assetPath}");
		}
	}

	/// <summary>
	/// Tests a given assets path for compliance with the ZPack specification.
	/// </summary>
	/// <param name="assetPath">The path to test.</param>
	/// <returns><see langword="true"/> if the path is valid; otherwise, <see langword="false"/>.</returns>
	public static bool IsValidAssetPath(string? assetPath) {
		if (string.IsNullOrEmpty(assetPath)) {
			return false;
		}

		ReadOnlySpan<char> trimmed = assetPath.AsSpan().Trim();

		return !ContainsIllegalCharacters().IsMatch(trimmed) && IsValidFileBase().IsMatch(trimmed);
	}
}
