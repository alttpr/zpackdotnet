using System.Collections;

namespace ZPackDotNet;

/// <summary>
/// Represents a &lt;groupChoice&gt; element.
/// </summary>
public sealed class ZPackGroupChoice :
		ZPackItem,
		IZPackContentsItem,
		ICollection<ZPackGroupBase> {
	private readonly List<ZPackGroupBase> _groups = [];

	/// <inheritdoc/>
	public sealed override string? Name { get; set; }

	/// <inheritdoc/>
	public sealed override Dictionary<XName, string> ExtensionAttributes { get; } = CreateExtensionDictionary();

	/// <summary>
	/// Gets the number of items contained in this collection.
	/// </summary>
	public int Count => _groups.Count;

	bool ICollection<ZPackGroupBase>.IsReadOnly => false;

	/// <inheritdoc/>
	public sealed override string Tag => "groupChoice";

	/// <summary>
	/// Gets or sets the item at the selected index.
	/// </summary>
	/// <param name="i">The index to select.</param>
	/// <returns>The item at index <paramref name="i"/>.</returns>
	public ZPackGroupBase this[int i] {
		get => _groups[i];
		set {
			ArgumentNullException.ThrowIfNull(value);
			_groups[i] = value;
		}
	}

	/// <inheritdoc cref="this[int]"/>
	public ZPackGroupBase this[Index i] {
		get => _groups[i];
		set {
			ArgumentNullException.ThrowIfNull(value);
			_groups[i] = value;
		}
	}

	/// <summary>
	/// Creates a new instance of the <see cref="ZPackGroupChoice"/>.
	/// </summary>
	public ZPackGroupChoice() : base() { }

	/// <inheritdoc/>
	public XElement CreateContentsElement() {
		XElement element = new(ZPackStandard.Contents_GroupChoice);

		foreach (ZPackGroupBase item in _groups) {
			element.Add(item.CreateContentsElement());
		}

		FinalizeElement(element);
		return element;
	}

	/// <inheritdoc/>
	public IEnumerator<ZPackGroupBase> GetEnumerator() {
		return _groups.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator() {
		return GetEnumerator();
	}

	/// <summary>
	/// Determines whether this collection contains a particular group.
	/// </summary>
	/// <param name="group">The group to locate.</param>
	/// <returns><see langword="true"/> if the group is found; otherwise, <see langword="false"/>.</returns>
	public bool Contains(ZPackGroupBase group) {
		ArgumentNullException.ThrowIfNull(group);
		return _groups.Contains(group);
	}

	/// <inheritdoc/>
	public void CopyTo(ZPackGroupBase[] array, int arrayIndex) {
		_groups.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Adds a group to the collection
	/// </summary>
	/// <param name="group">The group to add.</param>
	public void Add(ZPackGroupBase group) {
		ArgumentNullException.ThrowIfNull(group);
		_groups.Add(group);
	}

	/// <summary>
	/// Removes the first instance of a particular group from this collection.
	/// </summary>
	/// <param name="group">The group to remove.</param>
	/// <returns><see langword="true"/>
	/// if the group was removed.
	/// <see langword="false"/> if the group was not removed or was not present.
	/// </returns>
	public bool Remove(ZPackGroupBase group) {
		ArgumentNullException.ThrowIfNull(group);
		return _groups.Remove(group);
	}

	/// <summary>
	/// Removes all instances of a particular group from this collection.
	/// </summary>
	/// <param name="group">The group to remove.</param>
	public void RemoveAll(ZPackGroupBase group) {
		ArgumentNullException.ThrowIfNull(group);
		_groups.RemoveAll(o => ReferenceEquals(o, group));
	}

	/// <summary>
	/// Clears all groups from this collection.
	/// </summary>
	public void Clear() {
		_groups.Clear();
	}
}
