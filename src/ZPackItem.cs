using System.Diagnostics;

namespace ZPackDotNet;

/// <summary>
/// Represents a descendent of the &lt;contents&gt; element.
/// </summary>
[DebuggerDisplay("{DebuggerDisplay(),nq}")]
public abstract class ZPackItem : IZPackItem {
	/// <inheritdoc/>
	public abstract string? Name { get; set; }

	/// <inheritdoc/>
	public abstract Dictionary<XName, string> ExtensionAttributes { get; }

	/// <inheritdoc/>
	public abstract string Tag { get; }

	private string DebuggerDisplay() => $"<{Tag}>...</{Tag}>";

	// prevent directly extending this type.
	private protected ZPackItem() { }

	/// <summary>
	/// Finalizes an element by adding any necessary attributes
	/// from this instance's properties.
	/// </summary>
	/// <param name="element">The element to finalize.</param>
	protected virtual void FinalizeElement(XElement element) {
		element.ConditionallySetAttribute(ZPackStandard.Payload_Name, Name);

		foreach ((XName attribute, string value) in ExtensionAttributes) {
			element.SetAttributeValue(attribute, value);
		}
	}

	private protected static Dictionary<XName, string> CreateExtensionDictionary() {
		return new(ExtensionAttributesValidator.Instance);
	}
}
