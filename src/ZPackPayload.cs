using System.Diagnostics;

namespace ZPackDotNet;

/// <summary>
/// Represents any type of payload. This class is abstract.
/// </summary>
/// <remarks>
/// This class cannot be extended directly. Extend one of the following:
/// <list type="bullet">
/// <item><see cref="FilePayload"/></item>
/// <item><see cref="HexPayload"/></item>
/// <item><see cref="TextPayload"/></item>
/// </list>
/// </remarks>
public abstract class ZPackPayload : ZPackItem {
	/// <summary>
	/// Gets or sets the name of the author who created this payload
	/// that will populate the <c>author</c> attribute of its element.
	/// </summary>
	/// <remarks>
	/// A <see langword="null"/> author results in an omitted attribute.
	/// </remarks>
	public string? Author { get; set; }

	/// <inheritdoc/>
	public sealed override string? Name { get; set; }

	/// <inheritdoc/>
	public sealed override Dictionary<XName, string> ExtensionAttributes { get; } = CreateExtensionDictionary();

	/// <inheritdoc/>
	public override string ToString() {
		return Name ?? "Untitled payload";
	}

	// prevent directly extending this type.
	private protected ZPackPayload() : base() { }

	/// <summary>
	/// Creates the element representing this item in the manifest.
	/// </summary>
	/// <returns>A new <see cref="XElement"/> object.</returns>
	public abstract XElement CreateElement();

	/// <summary>
	/// Adds the name and author attributes along with any extension attributes to the given element.
	/// </summary>
	protected override void FinalizeElement(XElement element) {
		element.ConditionallySetAttribute(ZPackStandard.Payload_Author, Author);
		base.FinalizeElement(element);
	}

	/// <summary>
	/// Validates the format of this item's payload and throws if it is invalid.
	/// </summary>
	/// <exception cref="ZPackException">If the payload is invalid.</exception>
	protected virtual void Validate() { }

	/// <summary>
	/// Attempts to cast this instance to a specific payload type
	/// and throws if it fails.
	/// </summary>
	/// <typeparam name="T">The payload type to cast to.</typeparam>
	/// <returns>This instance as type <typeparamref name="T"/>.</returns>
	public T GetAsType<T>() where T : ZPackPayload {
		T? casted = this as T;

		if (casted is null) {
			ZPackException.Throw($"Wrong payload type! Expected: {nameof(T)}, got {GetType().Name}.");
		}

		return casted;
	}

	/// <summary>
	/// Represents an empty payload.
	/// </summary>
	public static readonly ZPackPayload Empty = new TextPayload();
}
