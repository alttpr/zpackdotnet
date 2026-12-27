using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Xml;

namespace ZPackDotNet;

/// <summary>
/// Represents a payload item target.
/// </summary>
public class PayloadTarget : IEquatable<PayloadTarget>, IComparable<PayloadTarget> {
	/// <summary>
	/// The case-sensitive target name.
	/// </summary>
	public string Name { get; }

	/// <summary>
	/// Creates a new instance of the <see cref="PayloadTarget"/> type
	/// with the given target name.
	/// </summary>
	/// <param name="targetName">The target name.</param>
	/// <exception cref="ZPackException">If the name is not spec-compliant.</exception>
	public PayloadTarget(string targetName) {
		ThrowIfBadName(targetName);

		Name = targetName;
	}

	// internal .ctor for pre-validated names
	internal PayloadTarget(string target, bool _) {
		Name = target;
	}

	/// <summary>
	/// Tests a given name for specification target name compliance.
	/// </summary>
	/// <param name="name">The target name to assess.</param>
	/// <returns><see langword="true"/> if the name is compliant; otherwise, <see langword="false"/>.</returns>
	public static bool ValidateTargetName(string name) {
		if (string.IsNullOrWhiteSpace(name)) {
			return false;
		}

		if (name.Contains(':')) {
			return false;
		}

		return XmlReader.IsName(name);
	}

	[StackTraceHidden]
	private static void ThrowIfBadName(string name) {
		if (!ValidateTargetName(name, out string? error)) {
			ZPackException.Throw(error);
		}
	}

	internal static bool ValidateTargetName(string name, [NotNullWhen(false)] out string? error) {
		if (!ValidateTargetName(name)) {
			if (string.IsNullOrWhiteSpace(name)) {
				error = "Targets must have a non-empty name.";

			} else if (name.Contains(':')) {
				error = "Target names cannot contain colons.";

			} else {
				error = "Target name contains invalid characters.";
			}

			return false;
		}

		error = null;
		return true;
	}

	/// <inheritdoc/>
	public sealed override string ToString() {
		return Name;
	}

	/// <inheritdoc/>
	public sealed override int GetHashCode() {
		return Name.GetHashCode();
	}

	/// <inheritdoc/>
	public sealed override bool Equals(object? other) {
		if (ReferenceEquals(this, other)) {
			return true;
		}

		if (other is PayloadTarget target) {
			return Name.Equals(target.Name);
		}

		return false;
	}

	/// <inheritdoc/>
	[OverloadResolutionPriority(5)]
	public bool Equals(PayloadTarget? other) {
		if (ReferenceEquals(this, other)) {
			return true;
		}

		if (other is not null) {
			return Name.Equals(other.Name);
		}

		return false;
	}

	int IComparable<PayloadTarget>.CompareTo(PayloadTarget? other) {
		return Name.CompareTo(other?.Name);
	}

	/// <summary>
	/// Represents an item without a target.
	/// <para>
	/// This member should only be used when a non-null placeholder is needed.
	/// Do not allow this target to reach the manifest.
	/// </para>
	/// </summary>
	public static readonly PayloadTarget Nowhere = new("zpack.null");
}
