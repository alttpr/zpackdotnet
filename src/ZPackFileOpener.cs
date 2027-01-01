using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.Xml;
using System.Xml.Schema;

namespace ZPackDotNet;

internal static class ZPackFileOpener {
	internal const string ValidationFailed = "ZPack validation failed:";

	/// <summary>
	/// Attempts to open a zpack file and turns recoverable exceptions into string errors.
	/// </summary>
	[StackTraceHidden]
	public static bool TryOpenSafe(Stream stream,
			int budget,
			[NotNullWhen(true)] out ZPackPackage? package,
			[NotNullWhen(false)] out string? error
		) {

		ArgumentNullException.ThrowIfNull(stream);
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(budget);

		bool good = false;
		package = null;

		try {
			good = TryOpenWrapper(stream, budget, out package, out error);

		} catch (ZPackException zpackException) {
			error = $"{ValidationFailed} {zpackException.Message}";

		} catch (Exception xmlException) when (xmlException is XmlException or XmlSchemaValidationException) {
			error = $"{ValidationFailed} manifest.xml is invalid or malformed: {xmlException.Message}";

		} catch (InvalidDataException dataException) {
			error = $"{ValidationFailed} archive is malformed: {dataException.Message}";

		} catch (Exception ioException) when (ioException is IOException or UnauthorizedAccessException) {
			error = $"Unable to access file: {ioException.Message}";

		}

		return good;
	}

	/// <summary>
	/// Attempts to open a zpack file and turns soft errors into hard exceptions.
	/// </summary>
	[StackTraceHidden]
	public static ZPackPackage TryOpenThrow(Stream stream, int budget) {
		ArgumentNullException.ThrowIfNull(stream);
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(budget);

		if (!TryOpenWrapper(stream, budget, out ZPackPackage? package, out string? error)) {
			ZPackException.Throw($"{ValidationFailed} {error}");
		}

		return package;
	}

	/// <summary>
	/// Attempts to open a zpack file and emits soft errors where possible.
	/// </summary>
	[StackTraceHidden]
	private static bool TryOpenWrapper(
			Stream stream,
			int budget,
			[NotNullWhen(true)] out ZPackPackage? package,
			[NotNullWhen(false)] out string? error
		) {

		// for reasons, budget argument validation is left to the caller

		ZipArchiveBudget tracker = new(budget);

		using ZipArchive archive = new(stream, ZipArchiveMode.Read, leaveOpen: true);

		ZipArchiveEntry? manifest = archive.GetEntry(ZPackStandard.ManifestPath);

		if (manifest is null) {
			package = null;
			error = $"packages must contain '{ZPackStandard.ManifestPath}' in the root directory.";
			return false;
		}

		int length = checked((int) manifest.Length + 100);

		tracker.Add(length);

		XmlReaderSettings xmlReaderSettings = new() {
			DtdProcessing = DtdProcessing.Prohibit,
			ValidationType = ValidationType.Schema,
			XmlResolver = null,
			MaxCharactersInDocument = length,
			Schemas = ZPackStandard.SchemaSet,
		};

		XElement? root;
		XDocument manifestXml;

		using (Stream manifestStream = manifest.Open())
		using (XmlReader reader = XmlReader.Create(manifestStream, xmlReaderSettings)) {
			manifestXml = XDocument.Load(reader);
			ZipArchiveBudget.Strobe(manifest, manifestStream);
		};

		manifestXml.Validate(ZPackStandard.SchemaSet, null);

		root = manifestXml.Root;

		if (root is null) {
			package = null;
			error = "missing root zpack element";
			return false;
		}

		if (root.Name != ZPackStandard.ZPack) {
			package = null;
			error = $"Manifest root must be a zpack element in the {ZPackStandard.NamespaceUri} namespace.";
			return false;
		}

		XElement? meta = root.Element(ZPackStandard.Meta);

		if (meta is null) {
			package = null;
			error = "Missing meta element.";
			return false;
		}

		if (meta.GetStringValueFromChildWithName(ZPackStandard.Meta_Name) is not string packageName) {
			package = null;
			error = "Manifest meta must contain a non-empty name element.";
			return false;
		}

		if (meta.Element(ZPackStandard.Meta_Properties) is XElement properties) {
			foreach (XElement child in properties.Elements()) {
				if (child.HasElements) {
					package = null;
					error = $"Child elements of <properties> must not contain children. Offender: {child.Name}.";
					return false;
				}
			}
		}

		package = new(packageName, true) {
			PackageAuthor = meta.GetStringValueFromChildWithName(ZPackStandard.Meta_Author),
			PackageGame = meta.GetStringValueFromChildWithName(ZPackStandard.Meta_Game),
		};

		string? version = meta.GetStringValueFromChildWithName(ZPackStandard.Meta_Version);

		if (!package.TrySetVersion(version)) {
			package = null;
			error = ZPackStandard.InvalidVersioningString(version);
			return false;
		}

		//
		// look up assets first so we can validate <file> paths
		//

		foreach (ZipArchiveEntry entry in archive.Entries) {
			if (entry.FullName.StartsWith(ZPackStandard.AssetsPath, StringComparison.Ordinal)) {
				if (entry.FullName.EndsWith('/')) {
					continue;
				}

				string assetPath = entry.FullName[ZPackStandard.AssetsPath.Length..];

				BinaryAsset asset = new(assetPath, entry, tracker);
				package._assets[assetPath] = asset;
			}
		}

		//
		// walk the tree
		//

		if (!TryParseContents(package, root.Element(ZPackStandard.Contents), out error)) {
			return false;
		}

		error = null;
		return true;
	}

	private static bool TryParseContents(ZPackPackage package, XElement? element, [NotNullWhen(false)] out string? error) {
		if (element is not XElement contentsElement) {
			error = null;
			return true;
		}

		foreach (XElement item in contentsElement.Elements()) {
			XName itemName = item.Name;

			if (itemName == ZPackStandard.Contents_File) {
				if (TryCreateFilePayload(package, item, out FilePayload? payload, out error)) {
					if (TryGetTarget(item, out ZPackTarget? target, out error)) {
						package._contents.Add(new TargetedPayload<FilePayload>(payload, target));
						continue;
					}
				}

			} else if (itemName == ZPackStandard.Contents_Hex) {
				if (TryCreateHexPayload(item, out HexPayload? payload, out error)) {
					if (TryGetTarget(item, out ZPackTarget? target, out error)) {
						package._contents.Add(new TargetedPayload<HexPayload>(payload, target));
						continue;
					}
				}

			} else if (itemName == ZPackStandard.Contents_Text) {
				if (TryCreateTextPayload(item, out TextPayload? payload, out error)) {
					if (TryGetTarget(item, out ZPackTarget? target, out error)) {
						package._contents.Add(new TargetedPayload<TextPayload>(payload, target));
						continue;
					}
				}

			} else if (itemName == ZPackStandard.Contents_Choice) {
				if (TryParseChoice(package, item, out ZPackChoice? choiceObj, out error)) {
					package._contents.Add(choiceObj);
					continue;
				}

			} else if (itemName == ZPackStandard.Contents_Group) {
				if (TryParseGroup(package, item, out ZPackGroup? groupObj, out error)) {
					package._contents.Add(groupObj);
					continue;
				}

			} else if (itemName == ZPackStandard.Contents_GroupChoice) {
				if (TryParseGroupChoice(package, item, out ZPackGroupChoice? groupChoiceObj, out error)) {
					package._contents.Add(groupChoiceObj);
					continue;
				}

			} else {
				error = InvalidElementError(item);
			}

			return false;
		}

		error = null;
		return true;
	}

	private static string InvalidElementError(XElement elem) {
		return $"unrecognized contents element: {elem.Name} | {elem}";
	}

	private static bool TryParseChoice(ZPackPackage package, XElement choiceElement, [NotNullWhen(true)] out ZPackChoice? choiceObj, [NotNullWhen(false)] out string? error) {
		if (!TryGetTarget(choiceElement, out ZPackTarget? choiceTarget, out error)) {
			choiceObj = null;
			return false;
		}

		choiceObj = new(choiceTarget) {
			Name = choiceElement.GetNameAttribute()
		};

		foreach (XElement choiceItem in choiceElement.Elements()) {
			XName choiceItemName = choiceItem.Name;

			if (choiceItemName == ZPackStandard.Contents_File) {
				if (TryCreateFilePayload(package, choiceItem, out FilePayload? payload, out error)) {
					if (TryGetNoTarget(choiceItem, out error)) {
						choiceObj.Add(payload);
						continue;
					}
				}

			} else if (choiceItemName == ZPackStandard.Contents_Hex) {
				if (TryCreateHexPayload(choiceItem, out HexPayload? payload, out error)) {
					if (TryGetNoTarget(choiceItem, out error)) {
						choiceObj.Add(payload);
						continue;
					}
				}

			} else if (choiceItemName == ZPackStandard.Contents_Text) {
				if (TryCreateTextPayload(choiceItem, out TextPayload? payload, out error)) {
					if (TryGetNoTarget(choiceItem, out error)) {
						choiceObj.Add(payload);
						continue;
					}
				}
			} else if (choiceItemName == ZPackStandard.Contents_Choice) {
				error = "choices must not contain other choices.";

			} else if (choiceItemName == ZPackStandard.Contents_Group) {
				error = "choices must not contain groups.";

			} else if (choiceItemName == ZPackStandard.Contents_GroupChoice) {
				error = "choices must not contain group choices.";

			} else {
				error = InvalidElementError(choiceItem);
			}

			return false;
		}

		error = null;
		return true;
	}

	private static bool TryParseGroup(ZPackPackage package, XElement groupElement, [NotNullWhen(true)] out ZPackGroup? groupObj, [NotNullWhen(false)] out string? error) {
		groupObj = new() {
			Name = groupElement.GetNameAttribute()
		};

		foreach (XElement groupItem in groupElement.Elements()) {
			XName groupItemName = groupItem.Name;

			if (groupItemName == ZPackStandard.Contents_File) {
				if (TryCreateFilePayload(package, groupItem, out FilePayload? payload, out error)) {
					if (TryGetTarget(groupItem, out ZPackTarget? target, out error)) {
						groupObj.Add(new TargetedPayload<FilePayload>(payload, target));
						continue;
					}
				}

			} else if (groupItemName == ZPackStandard.Contents_Hex) {
				if (TryCreateHexPayload(groupItem, out HexPayload? payload, out error)) {
					if (TryGetTarget(groupItem, out ZPackTarget? target, out error)) {
						groupObj.Add(new TargetedPayload<HexPayload>(payload, target));
						continue;
					}
				}

			} else if (groupItemName == ZPackStandard.Contents_Text) {
				if (TryCreateTextPayload(groupItem, out TextPayload? payload, out error)) {
					if (TryGetTarget(groupItem, out ZPackTarget? target, out error)) {
						groupObj.Add(new TargetedPayload<TextPayload>(payload, target));
						continue;
					}
				}
			} else if (groupItemName == ZPackStandard.Contents_Choice) {
				if (TryParseChoice(package, groupItem, out ZPackChoice? choiceObj, out error)) {
					groupObj.Add(choiceObj);
					continue;
				}

			} else if (groupItemName == ZPackStandard.Contents_Group) {
				error = "group elements must not contain other group elements.";

			} else if (groupItemName == ZPackStandard.Contents_GroupChoice) {
				error = "group elements must not contain groupChoice elements.";

			} else {
				error = InvalidElementError(groupItem);
			}

			groupObj = null;
			return false;
		}

		error = null;
		return true;
	}

	private static bool TryParseGroupChoice(ZPackPackage package, XElement groupChoiceElement, [NotNullWhen(true)] out ZPackGroupChoice? groupChoiceObj, [NotNullWhen(false)] out string? error) {
		groupChoiceObj = new() {
			Name = groupChoiceElement.GetNameAttribute(),
		};

		foreach (XElement groupChoiceItem in groupChoiceElement.Elements()) {
			XName groupChoiceItemName = groupChoiceItem.Name;

			if (groupChoiceItemName == ZPackStandard.Contents_File
					|| groupChoiceItemName == ZPackStandard.Contents_Hex
					|| groupChoiceItemName == ZPackStandard.Contents_Text) {
				error = "groupChoice elements must not contain payload elements.";

			} else if (groupChoiceItemName == ZPackStandard.Contents_Choice) {
				error = "groupChoice elements must not contain choice elements.";

			} else if (groupChoiceItemName == ZPackStandard.Contents_Group) {
				if (TryParseGroup(package, groupChoiceItem, out ZPackGroup? groupObj, out error)) {
					groupChoiceObj.Add(groupObj);
					continue;
				}

			} else if (groupChoiceItemName == ZPackStandard.Contents_GroupChoice) {
				error = "groupChoice elements must not contain other groupChoice elements.";

			} else {
				error = InvalidElementError(groupChoiceItem);
			}

			groupChoiceObj = null;
			return false;
		}

		error = null;
		return true;
	}

	private static bool TryCreateHexPayload(XElement hexElement, [NotNullWhen(true)] out HexPayload? payload, [NotNullWhen(false)] out string? error) {
		string hexValue = hexElement.Value;

		if (HexPayload.TryCreate(hexValue, out payload, out error)) {
			payload.Name = hexElement.GetNameAttribute();
			payload.Author = hexElement.GetAuthorAttribute();

			return true;
		}

		return false;
	}

	private static bool TryCreateTextPayload(XElement textElement, [NotNullWhen(true)] out TextPayload? payload, [NotNullWhen(false)] out string? error) {
		payload = new(textElement.Value) {
			Name = textElement.GetNameAttribute(),
			Author = textElement.GetAuthorAttribute(),
		};
		error = null;
		return true;
	}

	private static bool TryCreateFilePayload(ZPackPackage package, XElement fileElement, [NotNullWhen(true)] out FilePayload? payload, [NotNullWhen(false)] out string? error) {
		string itemPath = fileElement.Value.Trim();

		if (ZPackStandard.IsValidAssetPath(itemPath)) {
			if (package.ContainsAssetPath(itemPath)) {
				payload = new(itemPath) {
					Name = fileElement.GetNameAttribute(),
					Author = fileElement.GetAuthorAttribute(),
				};

				error = null;
				return true;

			} else {
				error = $"asset does not exist: {fileElement}";
			}

		} else {
			error = $"invalid asset path: {fileElement}";
		}

		payload = null;
		return false;
	}

	private static bool TryGetTarget(XElement element, [NotNullWhen(true)] out ZPackTarget? target, [NotNullWhen(false)] out string? error) {
		if (element.Attribute(ZPackStandard.Payload_Target) is XAttribute targetName) {
			string targ = targetName.Value.Trim(); // allow padding when reading XML

			if (ZPackTarget.IsValidTargetName(targ, out error)) {
				target = new(targ, true);
				return true;

			} else {
				target = null;
				return false;
			}
		}

		target = null;
		error = "Missing target attribute.";
		return false;
	}

	private static bool TryGetNoTarget(XElement element, [NotNullWhen(false)] out string? error) {
		if (element.Attribute(ZPackStandard.Payload_Target) is not null) {
			error = "this element should not define a target";
			return false;
		}

		error = null;
		return true;
	}
}
