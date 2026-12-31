namespace ZPackDotNet;

/// <summary>
/// Represents an item allowed as a child of the &lt;contents&gt; element.
/// </summary>
public interface IZPackContentsItem : IZPackItem {
	/// <summary>
	/// Creates the element representing this item in the manifest.
	/// </summary>
	/// <returns>A new <see cref="XElement"/> object.</returns>
	public abstract XElement CreateContentsElement();
}
