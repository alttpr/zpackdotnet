using System.Diagnostics;

namespace ZPackDotNet;

/// <summary>
/// Represents an asset in a package.
/// </summary>
/// <remarks>
/// This class cannot be directly inherited.
/// Extend <see cref="ZPackAsset{T}"/> to create custom types.
/// </remarks>
[DebuggerDisplay("{DebuggerDisplay(),nq}")]
public abstract class ZPackAsset {
	/// <summary>
	/// Returns the path to this asset relative to the <tt>assets/</tt> folder of the package.
	/// </summary>
	public string AssetPath { get; }

	/// <summary>
	/// Returns the length of this asset in bytes.
	/// </summary>
	public abstract int Length { get; }

	private string DebuggerDisplay() => $"Path: assets/{AssetPath}";

	/// <param name="assetPath">The path to this asset relative to the <tt>assets/</tt> folder of the package.</param>
	private protected ZPackAsset(string assetPath) {
		ZPackStandard.ThrowIfInvalidAssetPath(assetPath);
		AssetPath = assetPath;
	}

	/// <inheritdoc/>
	public override string ToString() {
		return AssetPath;
	}

	/// <summary>
	/// Writes the contents of this asset to the given stream.
	/// </summary>
	/// <param name="stream">The stream to write to.</param>
	/// <exception cref="ArgumentNullException"/>
	/// <exception cref="IOException"/>
	/// <exception cref="UnauthorizedAccessException"/>
	public abstract void WriteToStream(Stream stream);

	/// <summary>
	/// Attempts to cast this instance to a generic asset type and throws if it fails.
	/// </summary>
	/// <typeparam name="TContent">The type of content the asset instance holds.</typeparam>
	/// <returns>This instance's content.</returns>
	/// <exception cref="ZPackException">If this instance is not of the correct type.</exception>
	public ZPackAsset<TContent> GetAssetWithContent<TContent>() {
		ZPackAsset<TContent>? casted = this as ZPackAsset<TContent>;

		if (casted is null) {
			ZPackException.Throw($"Wrong asset type! Expected: {nameof(ZPackAsset)}<{nameof(TContent)}>, got {GetType().Name}.");
		}

		return casted;
	}

	/// <summary>
	/// Attempts to cast this instance to the given type and throws if it fails.
	/// </summary>
	/// <typeparam name="TAsset">The type of <see cref="ZPackAsset{T}"/> to return.</typeparam>
	/// <returns>This instance as the specified type.</returns>
	/// <exception cref="ZPackException">If this instance is not of the correct type.</exception>
	public TAsset RequireAsset<TAsset>() where TAsset : ZPackAsset {
		TAsset? casted = this as TAsset;

		if (casted is null) {
			ZPackException.Throw($"Wrong asset type! Expected: {nameof(TAsset)}, got {GetType().Name}.");
		}

		return casted;
	}
}

/// <summary>
/// Represents an asset and its associated content.
/// </summary>
/// <typeparam name="T">The type of content this asset holds.</typeparam>
public abstract class ZPackAsset<T> : ZPackAsset {
	/// <summary>
	/// Gets or sets the contents of this asset.
	/// </summary>
	public abstract T Content { get; set; }

	/// <summary>
	/// Creates a new instance of the <see cref="ZPackAsset{T}"/> type. 
	/// </summary>
	/// <param name="assetPath">The assets/ folder path of this asset.</param>
	protected ZPackAsset(string assetPath) : base(assetPath) { }

	/// <summary>
	/// Creates a new instance of the <see cref="ZPackAsset{T}"/> type
	/// with the specified assets path and contents.
	/// </summary>
	/// <param name="assetPath">The assets/ folder path of this asset.</param>
	/// <param name="content">The contents of this asset.</param>
	public ZPackAsset(string assetPath, T content) : base(assetPath) {
		Content = content;
	}
}
