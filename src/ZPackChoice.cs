using System.Collections;

namespace ZPackDotNet;

/// <summary>
/// Represents a &lt;choice&gt; element.
/// </summary>
public class ZPackChoice :
		ZPackItem,
		IHasTarget,
		IZPackContentsItem,
		IZPackGroupItem,
		ICollection<ZPackPayload> {
	private readonly List<ZPackPayload> _items = [];

	/// <inheritdoc />
	public ZPackTarget Target { get; }

	/// <inheritdoc/>
	public sealed override string? Name { get; set; }

	/// <inheritdoc/>
	public sealed override Dictionary<XName, string> ExtensionAttributes { get; } = CreateExtensionDictionary();

	/// <summary>
	/// Creates a new instance of the <see cref="ZPackChoice"/> type with the specified target.
	/// </summary>
	/// <param name="target">The payload target of this element.</param>
	public ZPackChoice(ZPackTarget target) {
		ArgumentNullException.ThrowIfNull(target);
		Target = target;
	}

	/// <summary>
	/// Gets the number of items contained in this collection.
	/// </summary>
	public int Count => _items.Count;

	bool ICollection<ZPackPayload>.IsReadOnly => false;

	/// <summary>
	/// Gets or sets the item at the selected index.
	/// </summary>
	/// <param name="i">The index to select.</param>
	/// <returns>The item at index <paramref name="i"/>.</returns>
	public ZPackPayload this[int i] {
		get => _items[i];
		set => _items[i] = value;
	}

	/// <inheritdoc cref="this[int]"/>
	public ZPackPayload this[Index i] {
		get => _items[i];
		set => _items[i] = value;
	}

	/// <inheritdoc/>
	public sealed override string Tag => "choice";

	/// <inheritdoc />
	public XElement CreateContentsElement() {
		return CreateTargetedElement();
	}

	/// <inheritdoc />
	public XElement CreateGroupElement() {
		return CreateTargetedElement();
	}

	/// <inheritdoc />
	public XElement CreateTargetedElement() {
		XElement element = new(ZPackStandard.Contents_Choice);

		foreach (ZPackPayload child in _items) {
			element.Add(child.CreateElement());
		}

		element.SetTarget(Target);

		FinalizeElement(element);

		return element;
	}

	/// <inheritdoc />
	public IEnumerator<ZPackPayload> GetEnumerator() {
		return _items.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator() {
		return _items.GetEnumerator();
	}

	/// <summary>
	/// Determines whether this collection contains a particular item.
	/// </summary>
	/// <param name="item">The item to locate.</param>
	/// <returns><see langword="true"/> if the item is found; otherwise, <see langword="false"/>.</returns>
	public bool Contains(ZPackPayload item) {
		ArgumentNullException.ThrowIfNull(item);

		return _items.Contains(item);
	}

	/// <inheritdoc />
	public void CopyTo(ZPackPayload[] array, int arrayIndex) {
		_items.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Adds an item to the collection
	/// </summary>
	/// <param name="item">The item to add.</param>
	public void Add(ZPackPayload item) {
		ArgumentNullException.ThrowIfNull(item);

		_items.Add(item);
	}

	/// <summary>
	/// Removes the first instance of a particular item from this collection.
	/// </summary>
	/// <param name="item">The item to remove.</param>
	/// <returns><see langword="true"/>
	/// if the item was removed.
	/// <see langword="false"/> if the item was not removed or was not present.
	/// </returns>
	public bool Remove(ZPackPayload item) {
		ArgumentNullException.ThrowIfNull(item);

		return _items.Remove(item);
	}

	/// <summary>
	/// Removes all instances of a particular item from this collection.
	/// </summary>
	/// <param name="item">The item to remove.</param>
	public void RemoveAll(ZPackPayload item) {
		ArgumentNullException.ThrowIfNull(item);

		_items.RemoveAll(o => ReferenceEquals(o, item));
	}

	/// <summary>
	/// Clears all items from this collection.
	/// </summary>
	public void Clear() {
		_items.Clear();
	}
}
