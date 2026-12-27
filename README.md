# ZPack.NET

ZPack.NET is a .NET library that facilitates working with the [ZPack file format](https://github.com/alttpr/zpack).

## Overview

- `ZPackPackage` handles `.zpack` files and manifests
  - Built in ZIP bomb security
  - Throws on DTD
- `ZPackAsset` handles items in the `assets/` folder
- `contents` elements:
  - `FilePayload` &ndash; `<file>`
  - `HexPayload` &ndash; `<hex>`
  - `TextPayload` &ndash; `<text>`
  - `Choice` &ndash; `<choice>`
  - `Group` &ndash; `<group>`
  - `GroupChoice` &ndash; `<groupChoice>`
- `ZPackException` communicates format-specific errors

Most types are unsealed, allowing extensions authors to write more derived classes with increased constraints and validation.
