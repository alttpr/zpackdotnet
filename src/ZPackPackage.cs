using System.Collections;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Xml;
using System.Xml.Schema;

namespace ZPackDotNet;

/// <summary>
/// Represents a ZPack package with assets and manifest.
/// </summary>
public sealed class ZPackPackage : IEnumerable<IZPackContentsItem> {
	/// <summary>
	/// Gets or sets the maximum number of bytes a ZIP archive
	/// is allowed to read.
	/// The default value is 16,777,216 bytes.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">If the value is negative or zero.</exception>
	public static int ZipBudget {
		get => Volatile.Read(ref field);
		set {
			ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
			Volatile.Write(ref field, value);
		}
	} = 16777216;

	private static readonly XName s_xmlns = "xmlns";

	private static readonly FileStreamOptions s_zipOptions = new() {
		Mode = FileMode.Create,
		Access = FileAccess.ReadWrite,
		Share = FileShare.None,
		Options = FileOptions.DeleteOnClose
	};

	/// <summary>
	/// Gets the string representing the ZPack version this instance is built with.
	/// </summary>
	public string ZPackVersion { get; } = "1.0";

	/// <summary>
	/// Gets or sets the name of this package.
	/// </summary>
	public string PackageName {
		get => _packageName;
		set {
			ThrowIfBadPackageName(value);
			_packageName = value;
		}
	}

	private string _packageName;

	/// <summary>
	/// Gets or sets the individual(s) who compiled this package.
	/// </summary>
	public string? PackageAuthor { get; set; }

	/// <summary>
	/// Gets or sets the version for this package.
	/// </summary>
	/// <exception cref="ZPackException">If an invalid version string is passed.</exception>
	public string? PackageVersion {
		get => _packageVersion;
		set => AssignPackageVersion(value);
	}

	private string? _packageVersion = null;

	/// <summary>
	/// Gets or sets the target game for this package.
	/// </summary>
	public string? PackageGame { get; set; }

	/// <summary>
	/// Gets the dictionary matching prefixes to extension namespaces.
	/// </summary>
	public Dictionary<string, XNamespace> ExtensionNamespaces { get; init; } = [];

	/// <summary>
	/// Gets the dictionary of key-value pairs for custom user properties.
	/// </summary>
	public Dictionary<string, string> CustomProperties { get; } = [];

	internal readonly List<IZPackContentsItem> _contents = [];
	internal readonly Dictionary<string, ZPackAsset> _assets = [];

	/// <summary>
	/// Gets the number of children contained in the contents element.
	/// </summary>
	public int ContentsCount => _contents.Count;

	/// <summary>
	/// Gets the number of assets contained in this package.
	/// </summary>
	public int AssetsCount => _assets.Count;

	/// <summary>
	/// Creates a new instance of the <see cref="ZPackPackage"/> type
	/// with the specified name.
	/// </summary>
	/// <param name="name">The name of this package.</param>
	/// <exception cref="ZPackException">If a null, empty, or white-space only name is given.</exception>
	public ZPackPackage(string name) {
		ThrowIfBadPackageName(name);
		_packageName = name;
	}

	/// <summary>
	/// Internal .ctor for pre-validated names.
	/// </summary>
	internal ZPackPackage(string name, bool _) {
		_packageName = name;
	}

	/// <inheritdoc/>
	public override string ToString() {
		return _packageName;
	}

	private XDocument CreateManifest() {
		XDocument ret = new();

		XElement root = new(ZPackStandard.ZPack);
		root.SetAttributeValue(ZPackStandard.ZPack_Version, ZPackVersion);
		root.SetAttributeValue(s_xmlns, ZPackStandard.Namespace);

		foreach ((string prefix, XNamespace ns) in ExtensionNamespaces) {
			root.SetAttributeValue(XNamespace.Xmlns + prefix, ns);
		}

		ret.Add(root);

		XElement meta = new(ZPackStandard.Meta);

		meta.Add(new XElement(ZPackStandard.Meta_Name) { Value = PackageName });

		if (PackageAuthor is not null) {
			meta.Add(new XElement(ZPackStandard.Meta_Author) { Value = PackageAuthor });
		}

		if (PackageVersion is not null) {
			meta.Add(new XElement(ZPackStandard.Meta_Version) { Value = PackageVersion });
		}

		if (PackageGame is not null) {
			meta.Add(new XElement(ZPackStandard.Meta_Game) { Value = PackageGame });
		}

		if (CustomProperties.Count != 0) {
			XElement tags = new(ZPackStandard.Meta_Properties);
			meta.Add(tags);

			foreach ((string tagName, string tagValue) in CustomProperties) {
				tags.Add(new XElement(tagName, tagValue));
			}
		}

		root.Add(meta);

		XElement contents = new(ZPackStandard.Contents);

		foreach (IZPackContentsItem item in _contents) {
			contents.Add(item.CreateContentsElement());
		}

		root.Add(contents);

		ret.Validate(ZPackStandard.SchemaSet, null);

		return ret;
	}

	[StackTraceHidden]
	private static void ThrowIfBadPackageName(string name) {
		if (string.IsNullOrWhiteSpace(name)) {
			ZPackException.Throw("Packages must contain a non-empty package name.");
		}
	}

	private static readonly XmlWriterSettings s_xmlWriterSettings = new() {
		Indent = true,
		IndentChars = "  ",
		Encoding = new System.Text.UTF8Encoding(false),
		OmitXmlDeclaration = false,
		NewLineChars = "\n",
		NamespaceHandling = NamespaceHandling.OmitDuplicates,
	};

	/// <summary>
	/// Attempts to add a given asset to the package.
	/// </summary>
	/// <param name="asset">The asset to add.</param>
	/// <returns>
	/// <see langword="true"/> if the asset was successfully added;
	/// otherwise, <see langword="false"/>.
	/// </returns>
	public bool TryAddAsset(ZPackAsset asset) {
		ArgumentNullException.ThrowIfNull(asset);
		return _assets.TryAdd(asset.AssetPath, asset);
	}

	/// <inheritdoc cref="TryAddAsset(ZPackAsset)" path="//summary|//param"/>
	/// <exception cref="ZPackException">If the asset's path is already used.</exception>
	public void AddAsset(ZPackAsset asset) {
		if (!TryAddAsset(asset)) {
			ZPackException.Throw($"An asset is already defined for the path '{asset.AssetPath}'");
		}
	}

	/// <summary>
	/// Sets the asset for a particular path.
	/// </summary>
	/// <param name="asset">The asset to add.</param>
	/// <param name="old">
	/// When this method returns, contains the reference to the previous asset at the path,
	/// or <see langword="null"/> if the path was not in use.
	/// </param>
	public void SetAsset(ZPackAsset asset, out ZPackAsset? old) {
		ArgumentNullException.ThrowIfNull(asset);
		ref ZPackAsset? slot = ref CollectionsMarshal.GetValueRefOrAddDefault(_assets, asset.AssetPath, out _);
		old = slot;
		slot = asset;
	}

	/// <summary>
	/// Removes an asset from this package if it is the same entry at its file path.
	/// </summary>
	/// <param name="asset">The asset object of the path to be removed.</param>
	/// <param name="existed">
	/// When this method returns, contains <see langword="true"/> if the path held any asset;
	/// otherwise, <see langword="false"/>.
	/// </param>
	/// <returns>
	/// <see langword="true"/>
	/// if the item was removed.
	/// <see langword="false"/> if the item was not removed or was not present.
	/// </returns>
	public bool RemoveExactAsset(ZPackAsset asset, out bool existed) {
		ArgumentNullException.ThrowIfNull(asset);

		existed = _assets.TryGetValue(asset.AssetPath, out ZPackAsset? occupant);

		if (existed) {
			if (ReferenceEquals(occupant, asset)) {
				_assets.Remove(asset.AssetPath);
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Removes the asset at a given path from this package.
	/// </summary>
	/// <param name="assetPath">The asset path to be removed.</param>
	/// <returns>
	/// <see langword="true"/>
	/// if the item was removed.
	/// <see langword="false"/> if the item was not removed or was not present.
	/// </returns>
	public bool RemoveAsset(string assetPath) {
		ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);
		return _assets.Remove(assetPath);
	}

	/// <summary>
	/// Tests this package for using a particular asset path.
	/// </summary>
	/// <param name="assetPath">The asset path to be tested.</param>
	/// <returns><see langword="true"/> if the path is used; otherwise, <see langword="false"/>.</returns>
	public bool ContainsAssetPath(string assetPath) {
		ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);
		return _assets.ContainsKey(assetPath);
	}

	/// <summary>
	/// Tries to obtain the asset at a given path.
	/// </summary>
	/// <param name="assetPath">The asset path to be tested.</param>
	/// <param name="asset">
	/// When this method returns, contains the reference <see langword="true"/> to the asset
	/// or <see langword="null"/> if it does not exist.
	/// </param>
	/// <returns><see langword="true"/> if the asset exists; otherwise, <see langword="false"/>.</returns>
	public bool TryGetAsset(string assetPath, [NotNullWhen(true)] out ZPackAsset? asset) {
		ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);
		return _assets.TryGetValue(assetPath, out asset);
	}

	/// <summary>
	/// Tries to obtain the asset at a given path.
	/// </summary>
	/// <param name="assetPath">The asset path to be tested.</param>
	/// <returns>The item at the specified path.</returns>
	/// <exception cref="ZPackException">If the asset does not exist.</exception>
	public ZPackAsset GetAsset(string assetPath) {
		ArgumentException.ThrowIfNullOrWhiteSpace(assetPath);

		if (!_assets.TryGetValue(assetPath, out ZPackAsset? asset)) {
			ZPackException.Throw($"package does not contain asset: {assetPath}");
		}

		return asset;
	}

	/// <summary>
	/// Tries to obtain the asset at the path associated with a given file payload.
	/// </summary>
	/// <param name="payload">The file payload with the asset path to be tested.</param>
	/// <returns>The item at the specified path.</returns>
	/// <exception cref="ZPackException">If the asset does not exist.</exception>
	public ZPackAsset GetAsset(FilePayload payload) {
		ArgumentNullException.ThrowIfNull(payload);
		return GetAsset(payload.AssetPath);
	}

	[StackTraceHidden]
	private void AssignPackageVersion(string? versionText) {
		if (!TrySetVersion(versionText)) {
			ZPackException.Throw(ZPackStandard.InvalidVersioningString(versionText));
		}
	}

	internal bool TrySetVersion(string? versionText) {
		if (string.IsNullOrWhiteSpace(versionText)) {
			_packageVersion = null;
			return true;
		}

		if (ZPackStandard.IsValidVersionString(versionText)) {
			_packageVersion = versionText;
			return true;
		}

		return false;
	}

	/// <inheritdoc cref="TryOpen(Stream, int, out ZPackPackage?, out string?)" path="//summary|//returns|//exception|//param[@name='stream' or @name='package']"/>
	public static bool TryOpen(Stream stream, [NotNullWhen(true)] out ZPackPackage? package) {
		return ZPackFileOpener.TryOpenSafe(stream, ZipBudget, out package, out _);
	}

	/// <inheritdoc cref="TryOpen(Stream, int, out ZPackPackage?, out string?)" path="//summary|//returns|//exception|//param[@name='stream' or @name='package' or @name='error']"/>
	public static bool TryOpen(
			Stream stream,
			[NotNullWhen(true)] out ZPackPackage? package,
			[NotNullWhen(false)] out string? error) {
		return ZPackFileOpener.TryOpenSafe(stream, ZipBudget, out package, out error);
	}

	/// <summary>
	/// Attempts opening a stream as a ZPack file.
	/// </summary>
	/// <param name="stream">The stream to read.</param>
	/// <param name="budget">The maximum number of bytes the stream is allowed decompress.</param>
	/// <param name="package">
	/// When this method returns this will contain
	/// a new <see cref="ZPackPackage"/> with the contents of the stream
	/// or <see langword="null"/> if the stream was invalid.
	/// </param>
	/// <param name="error">
	/// When this method returns this will contain
	/// <see langword="null"/> if the read was successful
	/// or a string explaining the failure that occurred.
	/// </param>
	/// <returns><see langword="true"/> if the stream contained a valid ZPack; otherwise, <see langword="false"/>.</returns>
	/// <exception cref="ArgumentNullException"/>
	/// <exception cref="ArgumentOutOfRangeException">If <paramref name="budget"/> is negative or zero.</exception>
	/// <exception cref="InvalidDataException">If the ZIP archive is malformed.</exception>
	public static bool TryOpen(
			Stream stream,
			int budget,
			[NotNullWhen(true)] out ZPackPackage? package,
			[NotNullWhen(false)] out string? error
		) {
		return ZPackFileOpener.TryOpenSafe(stream, budget, out package, out error);
	}

	/// <summary>
	/// Reads a ZPack file from a stream using the default budget.
	/// </summary>
	/// <param name="stream">The stream to read.</param>
	/// <returns>A new <see cref="ZPackPackage"/> with the manifest and assets of the zpack.</returns>
	/// <exception cref="ZPackException">If the package is invalid</exception>
	/// <exception cref="ArgumentNullException"/>
	/// <exception cref="InvalidDataException">If the ZIP archive is malformed.</exception>
	/// <exception cref="IOException"/>
	/// <exception cref="FileNotFoundException"/>
	/// <exception cref="UnauthorizedAccessException"/>
	public static ZPackPackage Open(Stream stream) {
		return ZPackFileOpener.TryOpenThrow(stream, ZipBudget);
	}

	/// <summary>
	/// Reads a <tt>.zpack</tt> file from a given stream using the specified budget.
	/// </summary>
	/// <param name="stream">The stream to read.</param>
	/// <param name="budget">The maximum number of bytes the stream is allowed decompress.</param>
	/// <inheritdoc cref="Open(Stream)" path="//exception|//returns"/>
	public static ZPackPackage Open(Stream stream, int budget) {
		return ZPackFileOpener.TryOpenThrow(stream, budget);
	}

	/// <summary>
	/// Saves this package to the specified file path.
	/// </summary>
	/// <param name="packagePath">The path of the file to save to.</param>
	/// <exception cref="ZPackException">If the package is invalid.</exception>
	/// <exception cref="ArgumentNullException"/>
	/// <exception cref="IOException"/>
	/// <exception cref="FileNotFoundException"/>
	/// <exception cref="UnauthorizedAccessException"/>
	public void Save(string packagePath) {
		using FileStream stream = new(packagePath, FileMode.Create);
		Save(stream);
	}

	/// <summary>
	/// Writes this package to the specified stream.
	/// </summary>
	/// <param name="stream">The stream to write to.</param>
	/// <inheritdoc cref="Save(string)" path="//exception"/>
	public void Save(Stream stream) {
		ArgumentNullException.ThrowIfNull(stream);

		//
		// revalidate properties
		//

		ThrowIfBadPackageName(_packageName);
		AssignPackageVersion(_packageVersion);

		if (FindFirstDuplicatedTarget(_contents, []) is ZPackTarget duplicated) {
			ZPackException.Throw($"The target '{duplicated.Name}' is reused in a conflicting manner.");
		}

		//
		// create zpack file
		//

		using FileStream tempStream = new(Path.GetTempFileName(), s_zipOptions);

		using (ZipArchive zpack = new(tempStream, ZipArchiveMode.Create, leaveOpen: true)) {
			ZipArchiveEntry manifest = zpack.CreateEntry(ZPackStandard.ManifestPath, CompressionLevel.NoCompression);

			using (Stream maniStream = manifest.Open())
			using (XmlWriter w = XmlWriter.Create(maniStream, s_xmlWriterSettings)) {
				CreateManifest().WriteTo(w);
			}

			//
			// walk the tree to validate <file> payloads
			//

			if (!TestIfAllFilesExist(_contents, out string? missingPath)) {
				ZPackException.Throw($"The referenced asset path '{missingPath}' does not have a corresponding asset.");
			}

			//
			// write individual files
			//

			ZipArchiveEntry assetsFolder = zpack.CreateEntry(ZPackStandard.AssetsPath);

			foreach ((string path, ZPackAsset asset) in _assets) {
				ZipArchiveEntry assetFile = zpack.CreateEntry($"{ZPackStandard.AssetsPath}{path}");

				using Stream assetStream = assetFile.Open();
				asset.WriteToStream(assetStream);
			}
		}

		stream.Reset();
		tempStream.Position = 0;
		tempStream.CopyTo(stream);
		stream.Flush();
	}

	private bool TestIfAllFilesExist(IEnumerable<IZPackItem> contents, [NotNullWhen(false)] out string? missingPath) {
		foreach (IZPackItem item in contents) {
			switch (item) {
				case FilePayload itemFp:
					if (!_assets.ContainsKey(itemFp.AssetPath)) {
						missingPath = itemFp.AssetPath;
						return false;
					}
					break;

				case ZPackChoice itemPc:
					foreach (ZPackPayload choice in itemPc) {
						if (choice is FilePayload choiceFp) {
							if (!_assets.ContainsKey(choiceFp.AssetPath)) {
								missingPath = choiceFp.AssetPath;
								return false;
							}
						}
					}
					break;

				case ZPackGroupChoice itemGc:
					if (!TestIfAllFilesExist(itemGc, out missingPath)) {
						return false;
					}
					break;

				case ZPackGroupBase itemGp:
					if (!TestIfAllFilesExist(itemGp, out missingPath)) {
						return false;
					}
					break;
			}
		}

		missingPath = null;
		return true;
	}

	/// <summary>
	/// Returns an enumerator for the children of the &lt;contents&gt; element.
	/// </summary>
	/// <returns>An enumerator.</returns>
	public IEnumerator<IZPackContentsItem> GetEnumerator() => _contents.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	/// <summary>
	/// Removes all children of the &lt;contents&gt; element.
	/// </summary>
	public void ClearContents() {
		_contents.Clear();
	}

	/// <summary>
	/// Clears all asset files from this package.
	/// </summary>
	public void ClearAssets() {
		_assets.Clear();
	}

	// TODO try adding target HashSet - but also see if there's need for it

	/// <summary>
	/// Tries adding a given item to the &lt;contents&gt; element of this package.
	/// </summary>
	/// <param name="item">The item to add.</param>
	/// <returns>
	/// <see langword="true"/>
	/// if the item was added and had no target conflicts; otherwise, <see langword="false"/>.
	/// </returns>
	public bool AddContent(IZPackContentsItem item) {
		ArgumentNullException.ThrowIfNull(item);

		switch (item) {
			case IHasTarget itemTargeted:
				if (IsTargetPresent(_contents, itemTargeted.Target)) {
					return false;
				}
				break;

			case ZPackGroupBase itemGroup:
				if (IsTargetPresent(_contents, itemGroup)) {
					return false;
				}
				break;
		}

		_contents.Add(item);

		return true;
	}

	/// <summary>
	/// Removes a given child item from the &lt;contents&gt; element of this package.
	/// </summary>
	/// <param name="item">The item to remove.</param>
	/// <returns>
	/// <see langword="true"/>
	/// if the item was removed.
	/// <see langword="false"/> if the item was not removed or was not present.
	/// </returns>
	public bool RemoveContent(IZPackContentsItem item) {
		ArgumentNullException.ThrowIfNull(item);
		return _contents.Remove(item);
	}

	private static ZPackTarget? FindFirstDuplicatedTarget(IEnumerable<IZPackItem> contents, HashSet<XName> used) {
		foreach (IZPackItem item in contents) {
			switch (item) {
				case IHasTarget itemFp:
					if (!used.Add(itemFp.Target.Name)) {
						return itemFp.Target;
					}
					break;

				case ZPackGroupChoice itemGc:
					if (FindFirstDuplicatedTargetWithoutAdding(itemGc, used) is ZPackTarget dupe1) {
						return dupe1;
					}
					break;

				case ZPackGroupBase itemGp:
					if (FindFirstDuplicatedTarget(itemGp, used) is ZPackTarget dupe2) {
						return dupe2;
					}
					break;
			}
		}

		return null;

		static ZPackTarget? FindFirstDuplicatedTargetWithoutAdding(IEnumerable<IZPackItem> contents, HashSet<XName> used) {
			foreach (IZPackItem item in contents) {
				switch (item) {
					case IHasTarget itemFp:
						if (used.Contains(itemFp.Target.Name)) {
							return itemFp.Target;
						}
						break;

					case ZPackGroupBase itemGp:
						if (FindFirstDuplicatedTargetWithoutAdding(itemGp, used) is ZPackTarget dupe2) {
							return dupe2;
						}
						break;
				}
			}

			return null;
		}
	}

	private static bool IsTargetPresent(IEnumerable<IZPackItem> contents, ZPackTarget target) {
		foreach (IZPackItem item in contents) {
			switch (item) {
				case IHasTarget itemFp:
					if (itemFp.Target == target) {
						return true;
					}
					break;

				case ZPackGroupBase itemGp:
					if (IsTargetPresent(itemGp, target)) {
						return true;
					}
					break;
			}
		}

		return false;
	}

	private static bool IsTargetPresent(IEnumerable<IZPackItem> contents, IEnumerable<IZPackItem> intersector) {
		HashSet<ZPackTarget> used = [];

		CollectDeterministicTargets(contents, used);
		return AreTargetsReused(intersector, used);
	}

	private static bool AreTargetsReused(IEnumerable<IZPackItem> items, HashSet<ZPackTarget> used) {
		foreach (IZPackItem item in items) {
			switch (item) {
				case IHasTarget itemFp:
					if (used.Contains(itemFp.Target)) {
						return true;
					}
					break;

				case ZPackGroupBase itemGp:
					if (AreTargetsReused(itemGp, used)) {
						return true;
					}
					break;
			}
		}

		return false;
	}

	private static void CollectDeterministicTargets(IEnumerable<IZPackItem> items, HashSet<ZPackTarget> used) {
		foreach (IZPackItem item in items) {
			switch (item) {
				case IHasTarget itemFp:
					used.Add(itemFp.Target);
					break;

				case ZPackGroupBase itemGp:
					CollectDeterministicTargets(itemGp, used);
					break;
			}
		}
	}

}
