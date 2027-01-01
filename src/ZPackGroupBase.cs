using System.Collections;

namespace ZPackDotNet;

/// <summary>
/// Base class for &lt;group&gt; elements.
/// This class is abtract.
/// </summary>
public abstract class ZPackGroupBase :
		ZPackItem,
		IZPackContentsItem,
		IEnumerable<IZPackGroupItem> {
	/// <inheritdoc/>
	public sealed override string? Name { get; set; }

	/// <inheritdoc/>
	public sealed override Dictionary<XName, string> ExtensionAttributes { get; } = CreateExtensionDictionary();

	/// <summary>
	/// Instantiantes a new instance of this type.
	/// </summary>
	protected ZPackGroupBase() : base() { } // make empty .ctor accessible

	/// <inheritdoc/>
	public sealed override string Tag => "group";

	/// <summary>
	/// Gets the number of items contained in this collection.
	/// </summary>
	public abstract int Count { get; }

	/// <inheritdoc/>
	public abstract XElement CreateContentsElement();

	/// <inheritdoc/>
	public abstract IEnumerator<IZPackGroupItem> GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() {
		return GetEnumerator();
	}
}
