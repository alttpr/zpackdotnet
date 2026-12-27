namespace ZPackDotNet;

/// <summary>
/// Represents an item that must specify a target attribute.
/// </summary>
public interface IHasTarget : IZPackItem {
	/// <summary>
	/// Gets the target of this item.
	/// </summary>
	public PayloadTarget Target { get; }

	/// <summary>
	/// Creates the element with <c>target</c> attribute
	/// representing this item in the manifest.
	/// </summary>
	/// <returns>A new <see cref="XElement"/> object.</returns>
	public XElement CreateTargetedElement();
}
