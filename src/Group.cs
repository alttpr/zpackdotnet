namespace ZPackDotNet;

/// <summary>
/// Represents a &lt;group&gt; with arbitrary child elements.
/// </summary>
public sealed class Group : GroupBase {
	private readonly List<IGroupItem> _items = [];

	/// <summary>
	/// Adds an item to this collection.
	/// </summary>
	/// <param name="item">The item to add.</param>
	/// <exception cref="ZPackException">If the item cannot be added to the group.</exception>
	public void Add(IGroupItem item) {
		if (!TryAdd(item)) {
			ZPackException.Throw("Unable to add item to group");
		}
	}

	/// <summary>
	/// Tries to add an item to this collection.
	/// </summary>
	/// <param name="item">The item to add.</param>
	/// <returns><see langword="true"/> if the item was added; otherwise, <see langword="false"/>.</returns>
	public bool TryAdd(IGroupItem item) {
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

		foreach (IGroupItem item in _items) {
			element.Add(item.CreateGroupElement());
		}

		element.ConditionallySetAttribute(ZPackStandard.Payload_Name, Name);

		return element;
	}

	/// <inheritdoc/>
	public override IEnumerator<IGroupItem> GetEnumerator() {
		return _items.GetEnumerator();
	}
}
