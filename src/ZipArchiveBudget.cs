using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;

namespace ZPackDotNet;

/// <summary>
/// Object that tracks a maximum budget for ZIP archive decompression.
/// </summary>
[StackTraceHidden]
[DebuggerDisplay("{DebuggerDisplay(),nq}")]
internal sealed class ZipArchiveBudget {
	private long _used; // long to preempt overflows
	private readonly int _budget;

	private string DebuggerDisplay() => $"Budget: {_used} / {_budget}";

	/// <summary>
	/// Creates a new instance of the <see cref="ZipArchiveBudget"/> type
	/// with the specified budget in bytes.
	/// </summary>
	/// <param name="budget">The maximum number of bytes this instance allows.</param>
	public ZipArchiveBudget(int budget) {
		_budget = budget;
	}

	public byte[] ReadFull(ZipArchiveEntry entry) {
		if ((ulong) entry.Length > int.MaxValue) {
			ThrowBudgetExceeded();
		}

		int length = (int) entry.Length;

		Add(length);

		byte[] ret = GC.AllocateUninitializedArray<byte>(length);

		using Stream stream = entry.Open();

		int read = stream.ReadAtLeast(ret, length, false);

		if (read != length || StreamHasMoreContent(stream)) {
			ThrowFakeSize(entry);
		}

		return ret;
	}

	/// <summary>
	/// Adds bytes to the tracked total and
	/// throws if the instance's _budget has been exceeded.
	/// </summary>
	/// <exception cref="ZPackException">If this instance's budget has been exceeded.</exception>
	public void Add(int size) {
		_used += (uint) size;

		if (_used > _budget) {
			ThrowBudgetExceeded();
		}
	}

	[DoesNotReturn]
	private void ThrowBudgetExceeded() {
		ZPackException.Throw($"ZIP decompression exceeded maximum budget of {_budget} bytes.");
	}

	/// <summary>
	/// Tries reading 1 byte from an entry's stream to
	/// confirm that there is no extra content.
	/// </summary>
	/// <exception cref="InvalidDataException">If the stream has more content.</exception>
	public static void Strobe(ZipArchiveEntry entry, Stream stream) {
		if (StreamHasMoreContent(stream)) {
			ThrowFakeSize(entry);
		}
	}

	[DoesNotReturn]
	private static void ThrowFakeSize(ZipArchiveEntry entry) {
		throw new InvalidDataException($"Invalid archive: {entry.FullName} header size does not match actual size.");
	}

	private static bool StreamHasMoreContent(Stream stream) {
		return stream.Read(stackalloc byte[1]) is not 0;
	}

}
