using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace ZPackDotNet;

/// <summary>
/// Hijacks hashing to validate ZPack compliance.
/// </summary>
internal sealed class ExtensionAttributesValidator : IEqualityComparer<XName> {
	public static readonly ExtensionAttributesValidator Instance = new();

	private ExtensionAttributesValidator() { }

	public bool Equals(XName? x, XName? y) {
		return x == y;
	}

	[StackTraceHidden]
	public int GetHashCode([DisallowNull] XName key) {
		if (key.Namespace == XNamespace.None || key.Namespace == ZPackStandard.Namespace) {
			ZPackException.Throw($"Extension attributes must belong to a fully qualified extension namespace.");
		}

		return key.GetHashCode();
	}
}
