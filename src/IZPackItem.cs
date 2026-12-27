namespace ZPackDotNet;

/// <summary>
/// Represents a descendent of the &lt;contents&gt; element.
/// </summary>
public interface IZPackItem {
	/// <summary>
	/// Gets or sets the name of this item that will populate the
	/// <c>name</c> attribute of its element.
	/// </summary>
	/// <remarks>
	/// A <see langword="null"/> name results in an omitted attribute.
	/// </remarks>
	public string? Name { get; set; }

	/// <summary>
	/// Gets the dictionary of extension attributes for this instance.
	/// </summary>
	/// <remarks>
	/// Attempting to add a key that is not under an external namespace
	/// will throw a <see cref="ZPackException"/>.
	/// </remarks>
	public Dictionary<XName, string> ExtensionAttributes { get; }

	/// <summary>
	/// Returns the string representation of the XML tag name used by this item.
	/// </summary>
	public string Tag { get; }
}
