using System.Buffers;
using System.Diagnostics.CodeAnalysis;

namespace ZPackDotNet;

/// <summary>
/// Represents a &lt;hex&gt; element.
/// </summary>
public class HexPayload : ZPackPayload {
	private const string ErrorEmpty = "hex payloads must not be empty.";
	private const string ErrorOddDigits = "hex payloads must contain an even number of digits.";
	private const string ErrorBadDigits = "hex payloads must only contain hexadecimal digits.";

	/// <summary>
	/// Case-insensitive digits matcher.
	/// </summary>
	private static readonly SearchValues<char> s_validHex = SearchValues.Create("0123456789ABCDEFabcdef");

	/// <inheritdoc/>
	public sealed override string Tag => "hex";

	/// <summary>
	/// Gets or sets the binary data of this item.
	/// </summary>
	public byte[] Data {
		get => _data;
		set => SetData(value);
	}

	private byte[] _data = [];

	/// <summary>
	/// Creates a new instance of the <see cref="HexPayload"/> type
	/// with a copy of the given data as its payload.
	/// </summary>
	/// <param name="data">The data to copy.</param>
	public HexPayload(byte[] data) {
		ArgumentNullException.ThrowIfNull(data);
		SetData(data);
	}

	/// <inheritdoc cref="HexPayload(byte[])"/>
	public HexPayload(ReadOnlySpan<byte> data) {
		SetData(data);
	}

	internal HexPayload(ReadOnlySpan<char> hexString) {
		hexString = hexString.Trim();

		if ((hexString.Length & 1) is not 0) {
			ZPackException.Throw(ErrorOddDigits);
		}

		_data = new byte[hexString.Length / 2];

		if (Convert.FromHexString(hexString, _data, out _, out _) is not OperationStatus.Done) {
			ZPackException.Throw(ErrorBadDigits);
		}
	}

	// internal .ctor for validated data without reallocation
	private HexPayload(byte[] data, bool _) {
		_data = data;
	}

	/// <summary>
	/// Sets the binary data of this payload to a copy of the given data.
	/// </summary>
	/// <param name="data">The data to copy.</param>
	protected void SetData(ReadOnlySpan<byte> data) {
		if (_data.Length == data.Length) {
			data.CopyTo(_data);
		} else {
			_data = [.. data];
		}
	}

	/// <inheritdoc />
	public override XElement CreateElement() {
		Validate();

		XElement element = new(ZPackStandard.Contents_Hex);

		if (Data.Length is 0) {
			ZPackException.Throw(ErrorEmpty);
		}

		string contents = Convert.ToHexString(Data);

		element.SetValue(contents);

		FinalizeElement(element);

		return element;
	}

	/// <summary>
	/// Tests a given string for being a valid hex payload.
	/// </summary>
	/// <param name="hexString">The string to test.</param>
	/// <returns><see langword="true"/> if the string is valid; otherwise, <see langword="false"/>.</returns>
	public static bool IsValidHexString(ReadOnlySpan<char> hexString) {
		hexString = hexString.Trim();

		if (hexString.Length % 2 != 0) {
			return false;
		}

		return !hexString.ContainsAnyExcept(s_validHex);
	}

	internal static bool TryCreate(ReadOnlySpan<char> hexString, [NotNullWhen(true)] out HexPayload? payload, [NotNullWhen(false)] out string? error) {
		hexString = hexString.Trim();

		if (hexString.IsWhiteSpace()) {
			error = ErrorEmpty;

		} else if (hexString.Length % 2 != 0) {
			error = ErrorOddDigits;

		} else {
			byte[] data = new byte[hexString.Length / 2];

			if (Convert.FromHexString(hexString, data, out _, out _) is not OperationStatus.Done) {
				error = ErrorBadDigits;

			} else {
				payload = new(data, true);
				error = null;
				return true;
			}
		}

		payload = null;
		return false;
	}

}
