using System.Diagnostics;

namespace ZPackDotNet;

/// <summary>
/// Represents any &lt;file&gt; element.
/// </summary>
[DebuggerDisplay("{DebuggerDisplay(),nq}")]
public class FilePayload : ZPackPayload {
	/// <inheritdoc/>
	public sealed override string Tag => "file";

	/// <summary>
	/// Gets or sets the relative path of the asset this element uses.
	/// </summary>
	public string AssetPath {
		get;
		set {
			ZPackStandard.ThrowIfInvalidAssetPath(value);
			field = value;
		}
	}

	private string DebuggerDisplay() => $"<file>{AssetPath}</file>";

	/// <summary>
	/// Creates a new instance of the <see cref="FilePayload"/> type
	/// using the specified asset path.
	/// </summary>
	/// <param name="assetPath">The path to this item's asset.</param>
	public FilePayload(string assetPath) {
		AssetPath = assetPath;
	}

	/// <inheritdoc/>
	public override string ToString() {
		return AssetPath;
	}

	/// <inheritdoc />
	public override XElement CreateElement() {
		Validate();

		XElement element = new(ZPackStandard.Contents_File);

		element.SetValue(AssetPath);

		FinalizeElement(element);

		return element;
	}
}
