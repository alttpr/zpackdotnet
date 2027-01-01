using System.Diagnostics;

namespace ZPackDotNet;

/// <summary>
/// Represents a payload with a target.
/// </summary>
[DebuggerDisplay("{DebuggerDisplay(),nq}")]
public class TargetedPayload :
		ZPackItem,
		IHasTarget,
		IZPackContentsItem,
		IZPackGroupItem {
	/// <inheritdoc/>
	public sealed override string? Name {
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
	public virtual ZPackPayload Payload { get; }

	/// <inheritdoc/>
	public sealed override Dictionary<XName, string> ExtensionAttributes => Payload.ExtensionAttributes;

	/// <inheritdoc/>
	public sealed override string Tag => Payload.Tag;

	/// <inheritdoc />
	public ZPackTarget Target { get; private protected init; }

	/// <summary>
	/// Gets the string name of the target.
	/// </summary>
	public string TargetName => Target.Name;

	private string DebuggerDisplay() => $"<{Payload.Tag} target=\"{Target.Name}\">";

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
	public TargetedPayload(ZPackPayload payload, ZPackTarget target) {
		ArgumentNullException.ThrowIfNull(payload);
		ArgumentNullException.ThrowIfNull(target);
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
	/// Implicit conversion to underlying payload.
	/// </summary>
	public static implicit operator ZPackPayload(TargetedPayload item) => item.Payload;
}

/// <summary>
/// Represents a payload with a target.
/// </summary>
public sealed class TargetedPayload<T> : TargetedPayload where T : ZPackPayload {
	/// <inheritdoc/>
	public override T Payload { get; }

	/// <summary>
	/// Creates a new instance of the <see cref="TargetedPayload{T}"/> type
	/// with the specified payload and target.
	/// </summary>
	/// <inheritdoc cref="TargetedPayload(ZPackPayload, ZPackTarget)" path="param"/>
	public TargetedPayload(T payload, ZPackTarget target) : base() {
		ArgumentNullException.ThrowIfNull(payload);
		ArgumentNullException.ThrowIfNull(target);
		Payload = payload;
		Target = target;
	}

	/// <summary>
	/// Implicit conversion to underlying payload.
	/// </summary>
	public static implicit operator T(TargetedPayload<T> item) => item.Payload;
}
