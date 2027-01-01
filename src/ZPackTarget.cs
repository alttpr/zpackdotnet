using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace ZPackDotNet;

/// <summary>
/// Represents a payload item target.
/// </summary>
[DebuggerDisplay("{Name,nq}")]
public class ZPackTarget : IEquatable<ZPackTarget>, IComparable<ZPackTarget> {
	/// <summary>
	/// The case-sensitive target name.
	/// </summary>
	public string Name {
		get;
		private init {
			field = value;
			_hashcode = value.GetHashCode();
		}
	}

	/// <summary>
	/// Cached hash, because this type is expected to be used in a lot of lookups.
	/// </summary>
	private readonly int _hashcode;

	/// <summary>
	/// Creates a new instance of the <see cref="ZPackTarget"/> type
	/// with the given target name.
	/// </summary>
	/// <param name="targetName">The target name. This name should not be padded.</param>
	/// <exception cref="ZPackException">If the name is not spec-compliant.</exception>
	public ZPackTarget(string targetName) {
		ThrowIfBadName(targetName);

		Name = targetName;
	}

	// internal .ctor for pre-validated names
	internal ZPackTarget(string targetName, bool _) {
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

			case TargetNameResult.Padded:
				error = "Target names should not be padded.";
				break;

			case TargetNameResult.Colonic:
				error = "Target names must not contain colons.";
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

	/// <summary>
	/// Determines whether two targets are equal.
	/// </summary>
	public static bool operator ==(ZPackTarget? a, ZPackTarget? b) => Equals(a, b);

	/// <summary>
	/// Determines whether two targets are not equal.
	/// </summary>
	public static bool operator !=(ZPackTarget? a, ZPackTarget? b) => !Equals(a, b);

	/// <inheritdoc/>
	public sealed override bool Equals([NotNullWhen(true)] object? other) {
		if (other is ZPackTarget target) {
			return Equals(this, target);
		}

		return false;
	}

	/// <inheritdoc/>
	[OverloadResolutionPriority(5)]
	public bool Equals([NotNullWhen(true)] ZPackTarget? other) {
		return Equals(this, other);
	}

	private static bool Equals(ZPackTarget? a, ZPackTarget? b) {
		if (ReferenceEquals(a, b)) {
			return true;
		}

		if (a is null || b is null) {
			return false;
		}

		if (a._hashcode != b._hashcode) {
			return false;
		}

		return a.Name == b.Name;
	}

	int IComparable<ZPackTarget>.CompareTo(ZPackTarget? other) {
		return Name.CompareTo(other?.Name, StringComparison.Ordinal);
	}

	/// <summary>
	/// Represents an item without a target.
	/// <para>
	/// This member should only be used when a non-null placeholder is needed.
	/// Do not allow this target to reach the manifest.
	/// </para>
	/// </summary>
	public static readonly ZPackTarget Nowhere = new("zpack.null");

	private static TargetNameResult TestTargetName(string name) {
		if (string.IsNullOrWhiteSpace(name)) {
			return TargetNameResult.Empty;
		}

		if (name.Length > 3) {
			if (char.IsWhiteSpace(name[0])) {
				return TargetNameResult.Padded;
			}

			if (char.IsWhiteSpace(name[^1])) {
				return TargetNameResult.Padded;
			}
		}

		if (name.Contains(':')) {
			return TargetNameResult.Colonic;

		}

		if (!System.Xml.XmlReader.IsName(name)) {
			return TargetNameResult.InvalidCharacters;
		}

		return TargetNameResult.Good;
	}

	private enum TargetNameResult {
		Good = 0,
		Empty,
		Colonic,
		InvalidCharacters,
		Padded,
	}
}
