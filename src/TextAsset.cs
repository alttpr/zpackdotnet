using System.Runtime.CompilerServices;
using System.Text;

namespace ZPackDotNet;

/// <summary>
/// Represents an asset with text.
/// </summary>
/// <remarks>
/// This type assumes UTF-8 encoding without BOM.
/// </remarks>
public class TextAsset : ZPackAsset<string> {
	/// <summary>
	/// Returns the length of this asset in UTF-8 bytes.
	/// </summary>
	public sealed override int Length => _length;

	/// <summary>
	/// The length of the text in bytes when written to a file.
	/// </summary>
	protected int _length = 0;

	/// <inheritdoc/>
	public override string Content {
		get;
		set {
			if (value is null) {
				field = string.Empty;
				_length = 0;

			} else {
				field = value;
				_length = Encoding.UTF8.GetByteCount(value);
			}
		}
	}

	/// <summary>
	/// Creates a new instance of the <see cref="TextAsset"/> type with the given contents.
	/// </summary>
	/// <inheritdoc cref="ZPackAsset{T}(string, T)" path="//param"/>
	[OverloadResolutionPriority(1)]
	public TextAsset(string assetPath, string content) : base(assetPath) {
		Content = content;
	}

	/// <inheritdoc cref="TextAsset(string, string)"/>
	public TextAsset(string assetPath, ReadOnlySpan<char> content) : base(assetPath) {
		Content = new(content);
	}

	/// <summary>
	/// Creates a new <see cref="BinaryAsset"/> with data loaded from a stream.
	/// </summary>
	/// <param name="assetPath"><inheritdoc cref="ZPackAsset(string)" path="//param[@name='assetPath']"/></param>
	/// <param name="stream">The stream to load data from.</param>
	public TextAsset(string assetPath, Stream stream) : base(assetPath) {
		ArgumentNullException.ThrowIfNull(stream);
		using StreamReader reader = new(stream, Encoding.UTF8, true, -1, true);
		Content = reader.ReadToEnd();
	}

	/// <summary>
	/// Changes this instance's content to a copy of the given data.
	/// </summary>
	/// <remarks>
	/// Prefer direct assignment to Content when using strings.
	/// </remarks>
	/// <param name="content">The collection of characters to copy.</param>
	public void SetText(ReadOnlySpan<char> content) {
		Content = new(content);
	}

	/// <inheritdoc/>
	public override void WriteToStream(Stream stream) {
		ArgumentNullException.ThrowIfNull(stream);
		using StreamWriter writer = new(stream, Encoding.UTF8, -1, true);
		writer.Write(Content);
	}
}
