using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace ZPackDotNet;

/// <summary>
/// The exception that is thrown when a ZPack package or property is invalid,
/// or when an action would have created an invalid package or
/// unresolvable issue.
/// </summary>
public sealed class ZPackException : Exception {
	/// <summary>
	/// Initializes a new <see cref="ZPackException"/> with a specified message.
	/// </summary>
	/// <inheritdoc path="//param"/>
	public ZPackException(string? message) : base(message) { }

	/// <summary>
	/// Initializes a new <see cref="ZPackException"/> with a specified message
	/// and a reference to the inner exception that caused this error.
	/// </summary>
	/// <inheritdoc path="//param"/>
	public ZPackException(string? message, Exception? innerException) : base(message, innerException) { }

	/// <summary>
	/// Throws a <see cref="ZPackException"/> with a specified message.
	/// </summary>
	[DoesNotReturn]
	[StackTraceHidden]
	public static void Throw(string message) {
		throw new ZPackException(message);
	}
}
