using System.Reflection;

namespace ZPackDotNet;

internal static class Helpers {
	internal static Assembly LibraryAssembly { get; } = typeof(Helpers).Assembly;

	extension<T>(List<T> list) {
		public void RemoveAllCopies(T item) {
			while (list.Remove(item)) ;
		}
	}

	extension(Stream stream) {
		public void Reset() {
			if (stream.CanSeek) {
				stream.Position = 0;
				stream.SetLength(0);
			}
		}
	}

	extension(XElement element) {
		public void ConditionallySetAttribute<T>(XName name, T? value) {
			if (value is T theValue) {
				element.SetAttributeValue(name, theValue);
			}
		}

		public void SetTarget(PayloadTarget target) {
			element.SetAttributeValue(ZPackStandard.Payload_Target, target.Name);
		}

		public string? GetStringValueFromChildWithName(XName childName) {
			if (element.Element(childName) is XElement child) {
				if (!string.IsNullOrWhiteSpace(child.Value)) {
					return child.Value.Trim();
				}
			}

			return null;
		}

		public string? GetNameAttribute() {
			if (element.Attribute(ZPackStandard.Payload_Name) is XAttribute name) {
				if (!string.IsNullOrWhiteSpace(name.Value)) {
					return name.Value.Trim();
				}
			}

			return null;
		}

		public string? GetAuthorAttribute() {
			if (element.Attribute(ZPackStandard.Payload_Author) is XAttribute name) {
				if (!string.IsNullOrWhiteSpace(name.Value)) {
					return name.Value.Trim();
				}
			}

			return null;
		}
	}
}
