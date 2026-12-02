# Changelog

## [2.2.0] - 2026-11-30
### Added
- Added `DecodeResponseAutomatically` option (default `false`, preserving the previous behavior). When enabled, compressed responses (`Content-Encoding`: gzip, deflate, br) are decompressed automatically, fixing garbled response bodies. In that case the task also sends an `Accept-Encoding` header, and `Content-Encoding` and `Content-Length` are no longer present in the result headers for decompressed responses.

## [2.1.0] - 2026-11-06
### Added
- Added `SecretHeaders` to the Input tab so header values can be treated as secrets in the Frends UI.

## [2.0.0] - 2026-10-26
### Added
- Added ThrowErrorOnFailure and ErrorMessageOnFailure options. By default errors are still thrown as before; when ThrowErrorOnFailure is false the Task returns Success = false and an Error object instead.
- Added Error property to the Task result.
- **[Breaking Change]** Task rethrows exception when occured instead of creating a new generic Exception.
### Changed
- Task now targets .NET 8.

## [1.6.0] - 2026-10-20
### Changed
- HTTP client cache key is now derived with PBKDF2-SHA256.

## [1.5.0] - 2026-05-13
### Added
- Added UseProxy, ProxyUrl, ProxyUsername, ProxyPassword, HttpProtocolVersion, and SslProtocolVersion options with proxy handler and protocol configuration support.

## [1.4.0] - 2026-03-02
### Added
- Added CertificateStoreLocation option to allow selection between CurrentUser and LocalMachine certificate stores when using certificate authentication.

## [1.3.0] - 2025-05-15
### Changed
- Added new Overwrite parameter to control whether the downloaded file should replace an existing one.
- Use the default parameter value ('false') if you want the task to work as before.

## [1.2.0] - 2025-03-25
### Changed
- Update packages:
  System.Runtime.Caching  7.0.0  -> 9.0.3
  coverlet.collector      3.1.0  -> 6.0.4
  Microsoft.NET.Test.Sdk  16.7.0 -> 17.13.0
  MSTest.TestAdapter      2.1.2  -> 3.8.3
  MSTest.TestFramework    2.1.2  -> 3.8.3

## [1.1.0] - 2024-12-30
### Changed
- Descriptions of ClientCertificate suboptions includes clearer information about usage in terms of different types of ClientCertificate.

## [1.0.0] - 2023-01-27
### Added
- Initial implementation.
