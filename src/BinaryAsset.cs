using System.IO.Compression;

namespace ZPackDotNet;

/// <summary>
/// Represents a binary data asset.
/// </summary>
public class BinaryAsset : ZPackAsset<byte[]> {
	/// <inheritdoc/>
	public sealed override int Length => _data.Length;

	/// <inheritdoc/>
	public sealed override byte[] Content {
		get => _data;
		set => SetData(value);
	}

	private byte[] _data = [];

	/// <summary>
	/// Internal use .ctor for reading directly from archives.
	/// </summary>
	internal BinaryAsset(string assetPath, ZipArchiveEntry entry, ZipArchiveBudget tracker) : base(assetPath) {
		_data = tracker.ReadFull(entry);
	}

	/// <summary>
	/// Creates a new <see cref="BinaryAsset"/> with data loaded from a stream.
	/// </summary>
	/// <param name="assetPath"><inheritdoc cref="ZPackAsset(string)" path="//param[@name='assetPath']"/></param>
	/// <param name="stream">The stream to load data from.</param>
	public BinaryAsset(string assetPath, Stream stream) : base(assetPath) {
		ArgumentNullException.ThrowIfNull(stream);

		using MemoryStream buffer = new();
		stream.CopyTo(buffer);

		_data = buffer.ToArray();
	}

	/// <summary>
	/// Creates a new <see cref="BinaryAsset"/> with a copy of the given data.
	/// </summary>
	/// <param name="assetPath"><inheritdoc cref="ZPackAsset(string)" path="//param[@name='assetPath']"/></param>
	/// <param name="data">The data to copy.</param>
	public BinaryAsset(string assetPath, byte[] data) : base(assetPath) {
		ArgumentNullException.ThrowIfNull(data);
		SetData(data);
	}

	/// <inheritdoc cref="BinaryAsset(string,byte[])"/>
	public BinaryAsset(string assetPath, ReadOnlySpan<byte> data) : base(assetPath) {
		SetData(data);
	}

	/// <summary>
	/// Changes this instance's data to a copy of the given data.
	/// </summary>
	/// <param name="data">The data to copy.</param>
	public void SetData(ReadOnlySpan<byte> data) {
		if (_data.Length == data.Length) {
			data.CopyTo(_data);

		} else {
			_data = [.. data];
		}
	}

	/// <inheritdoc/>
	public sealed override void WriteToStream(Stream stream) {
		ArgumentNullException.ThrowIfNull(stream);
		stream.Write(_data);
	}
}
