using System.Collections;

namespace ZPackDotNet;

/// <summary>
/// Base class for &lt;group&gt; elements.
/// This class is abtract.
/// </summary>
public abstract class GroupBase :
		ZPackItem,
		IContentsItem,
		IEnumerable<IGroupItem>,
		IEnumerable<IContentsItem> {
	/// <inheritdoc/>
	public sealed override string? Name { get; set; }

	/// <inheritdoc/>
	public override Dictionary<XName, string> ExtensionAttributes { get; } = CreateExtensionDictionary();

	/// <summary>
	/// Instantiantes a new instance of this type.
	/// </summary>
	protected GroupBase() : base() { } // make empty .ctor accessible

	/// <inheritdoc/>
	public sealed override string Tag => "group";

	/// <inheritdoc/>
	public abstract XElement CreateContentsElement();

	/// <inheritdoc/>
	public abstract IEnumerator<IGroupItem> GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() {
		return GetEnumerator();
	}

	IEnumerator<IContentsItem> IEnumerable<IContentsItem>.GetEnumerator() {
		return GetEnumerator();
	}
}
