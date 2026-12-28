namespace ZPackDotNet;

/// <summary>
/// Represents a payload with a target.
/// </summary>
public class TargetedPayload :
		ZPackItem,
		IHasTarget,
		IContentsItem,
		IGroupItem {
	/// <inheritdoc/>
	public override string? Name {
		get => Payload.Name;
		set => Payload.Name = value;
	}

	/// <inheritdoc/>
	public string? Author {
		get => Payload.Author;
		set => Payload.Author = value;
	}

	/// <summary>
	/// Gets this instance's underlying payload.
	/// </summary>
	public virtual Payload Payload { get; }

	/// <inheritdoc/>
	public override Dictionary<XName, string> ExtensionAttributes => Payload.ExtensionAttributes;

	/// <inheritdoc/>
	public override string Tag => Payload.Tag;

	/// <inheritdoc />
	public PayloadTarget Target { get; internal init; }

	// prevent extending this class
#pragma warning disable CS8618 // allow null, because this is just a dummy
	private protected TargetedPayload() { }
#pragma warning restore

	/// <summary>
	/// Creates a new instance of the <see cref="TargetedPayload"/> type
	/// with the specified payload and target.
	/// </summary>
	/// <param name="payload">The payload item.</param>
	/// <param name="target">The target of the payload.</param>
	public TargetedPayload(Payload payload, PayloadTarget target) {
		Payload = payload;
		Target = target;
	}

	/// <inheritdoc />
	public XElement CreateTargetedElement() {
		if (Target is null) {
			ZPackException.Throw("Missing target attribute on payload.");
		}

		XElement element = Payload.CreateElement();

		element.SetTarget(Target);

		return element;
	}

	/// <inheritdoc />
	public XElement CreateContentsElement() {
		return CreateTargetedElement();
	}

	/// <inheritdoc />
	public XElement CreateGroupElement() {
		return CreateTargetedElement();
	}

	/// <summary>
	/// Implicit conversion 
	/// </summary>
	public static implicit operator Payload(TargetedPayload item) => item.Payload;
}

/// <summary>
/// Represents a payload with a target.
/// </summary>
public sealed class TargetedPayload<T> : TargetedPayload where T : Payload {
	/// <inheritdoc/>
	public override T Payload { get; }

	/// <summary>
	/// Creates a new instance of the <see cref="TargetedPayload{T}"/> type
	/// with the specified payload and target.
	/// </summary>
	/// <inheritdoc cref="TargetedPayload(Payload, PayloadTarget)" path="param"/>
	public TargetedPayload(T payload, PayloadTarget target) : base() {
		Payload = payload;
		Target = target;
	}

	/// <summary>
	/// Implicit conversion 
	/// </summary>
	public static implicit operator T(TargetedPayload<T> item) => item.Payload;
}
