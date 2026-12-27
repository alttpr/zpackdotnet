using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace ZPackDotNet;

/// <summary>
/// Represents a payload item target.
/// </summary>
public class PayloadTarget : IEquatable<PayloadTarget>, IComparable<PayloadTarget> {
	/// <summary>
	/// The case-sensitive target name.
	/// </summary>
	public string Name {
		get;
		init {
			field = value;
			_hashcode = value.GetHashCode();
		}
	}

	private readonly int _hashcode;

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
	internal PayloadTarget(string targetName, bool _) {
		Name = targetName;
	}

	/// <summary>
	/// Tests a given name for specification target name compliance.
	/// </summary>
	/// <param name="name">The target name to test.</param>
	/// <returns><see langword="true"/> if the name is compliant; otherwise, <see langword="false"/>.</returns>
	public static bool IsValidTargetName(string name) {
		return TestTargetName(name) is TargetNameResult.Good;
	}

	[StackTraceHidden]
	private static void ThrowIfBadName(string name) {
		if (!IsValidTargetName(name, out string? error)) {
			ZPackException.Throw(error);
		}
	}

	/// <inheritdoc cref="IsValidTargetName(string)" path="//summary|//returns"/>
	/// <param name="name"><inheritdoc cref="IsValidTargetName(string)" path="//param[@name='name']"/></param>
	/// <param name="error">
	/// When this method returns this will contain
	/// <see langword="null"/> if the name is compliant
	/// or a string explaining the issue with the name.
	/// </param>
	public static bool IsValidTargetName(string name, [NotNullWhen(false)] out string? error) {
		switch (TestTargetName(name)) {
			case TargetNameResult.Good:
				error = null;
				return true;

			case TargetNameResult.Empty:
				error = "Targets must have a non-empty name.";
				break;

			case TargetNameResult.Colonic:
				error = "Target names cannot contain colons.";
				break;

			case TargetNameResult.InvalidCharacters:
				error = "Target name contains invalid characters.";
				break;

			default:
				error = "Unknown problem";
				break;
		}

		return false;
	}

	/// <inheritdoc/>
	public sealed override string ToString() {
		return Name;
	}

	/// <inheritdoc/>
	public sealed override int GetHashCode() {
		return _hashcode;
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

	private static TargetNameResult TestTargetName(string name) {
		if (string.IsNullOrWhiteSpace(name)) {
			return TargetNameResult.Empty;

		} else if (name.Contains(':')) {
			return TargetNameResult.Colonic;

		} else if (!System.Xml.XmlReader.IsName(name)) {
			return TargetNameResult.InvalidCharacters;
		}

		return TargetNameResult.Good;
	}

	private enum TargetNameResult {
		Good = 0,
		Empty,
		Colonic,
		InvalidCharacters,
	}
}
