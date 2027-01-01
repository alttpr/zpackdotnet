namespace ZPackDotNet;

/// <summary>
/// Represents a &lt;group&gt; with arbitrary child elements.
/// </summary>
public sealed class ZPackGroup : ZPackGroupBase {
	private readonly List<IZPackGroupItem> _items = [];

	/// <inheritdoc/>
	public override int Count => _items.Count;

	/// <summary>
	/// Adds an item to this collection.
	/// </summary>
	/// <param name="item">The item to add.</param>
	/// <exception cref="ZPackException">If the item cannot be added to the group.</exception>
	public void Add(IZPackGroupItem item) {
		if (!TryAdd(item)) {
			ZPackException.Throw("Unable to add item to group");
		}
	}

	/// <summary>
	/// Tries to add an item to this collection.
	/// </summary>
	/// <param name="item">The item to add.</param>
	/// <returns><see langword="true"/> if the item was added; otherwise, <see langword="false"/>.</returns>
	public bool TryAdd(IZPackGroupItem item) {
		ArgumentNullException.ThrowIfNull(item);

		if (_items.Any(o => o.Target == item.Target)) {
			return false;

		} else {
			_items.Add(item);
			return true;
		}
	}

	/// <inheritdoc/>
	public override XElement CreateContentsElement() {
		XElement element = new(ZPackStandard.Contents_Group);

		foreach (IZPackGroupItem item in _items) {
			element.Add(item.CreateGroupElement());
		}

		FinalizeElement(element);

		return element;
	}

	/// <inheritdoc/>
	public override IEnumerator<IZPackGroupItem> GetEnumerator() {
		return _items.GetEnumerator();
	}
}
