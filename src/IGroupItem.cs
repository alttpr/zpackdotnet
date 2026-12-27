namespace ZPackDotNet;

/// <summary>
/// Represents an item allowed as a child of the &lt;group&gt; element.
/// </summary>
public interface IGroupItem : IZPackItem, IHasTarget, IContentsItem {
	/// <summary>
	/// Creates the element representing this item as a child of a
	/// &lt;group&gt; element in the manifest.
	/// </summary>
	/// <returns>A new <see cref="XElement"/> object.</returns>
	public XElement CreateGroupElement();
}
