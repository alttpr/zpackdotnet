using System.Diagnostics.CodeAnalysis;

namespace ZPackDotNet;

/// <summary>
/// Represents a &lt;text&gt; payload.
/// </summary>
public class TextPayload : ZPackPayload {
	/// <inheritdoc/>
	public sealed override string Tag => "text";

	/// <summary>
	/// Gets or sets the string contents of this instance.
	/// </summary>
	[AllowNull]
	public string Content {
		get;
		set => field = value ?? string.Empty;
	}

	/// <summary>
	/// Creates a new instance of the <see cref="TextPayload"/> type
	/// with an empty string as its content.
	/// </summary>
	public TextPayload() {
		Content = string.Empty;
	}

	/// <summary>
	/// Creates a new instance of the <see cref="TextPayload"/> type
	/// with the specified string as its content.
	/// </summary>
	/// <param name="content">The string content.</param>
	public TextPayload(string content) {
		Content = content;
	}

	/// <inheritdoc />
	public override XElement CreateElement() {
		Validate();

		XElement element = new(ZPackStandard.Contents_Text);

		if (Content is not null) {
			element.SetValue(Content);
		}

		FinalizeElement(element);

		return element;
	}
}
