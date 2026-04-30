# RestSharp Isolation Design

**Date:** 2026-04-30  
**Status:** Approved  
**Approach:** Isolate and Replace BrightcoveAuthenticator

## Problem Statement

The Sitecore Media Framework Brightcove Connector uses RestSharp 104.2.0, which contains known security vulnerabilities. The codebase has two layers of RestSharp usage:

1. **Direct RestSharp 104.2.0** - Used in `BrightcoveAthenticator.cs` for custom authentication
2. **Sitecore.RestSharp wrapper (v1.1.70)** - Framework package used throughout for API calls

**Constraints:**
- Running on Sitecore 10.4
- Cannot modify Sitecore.RestSharp (third-party framework package)
- Must maintain backward compatibility with existing implementations
- Need to address security, compliance, and maintenance concerns

## Solution Overview

Replace `BrightcoveAthenticator` to eliminate direct RestSharp usage from our code while maintaining compatibility with Sitecore.RestSharp. This achieves:

- Removes direct dependency on vulnerable RestSharp from our codebase
- Maintains backward compatibility via deprecated wrapper
- Minimal risk (single file scope)
- Clear future migration path

## Architecture

### Component Structure

Create three new classes in `src/Security/`:

#### 1. BrightcoveAuthenticationHandler (RestSharp-free)
Core authentication logic without any RestSharp dependencies.

**Responsibilities:**
- Store authentication credentials (PublisherId, ReadToken, WriteToken)
- Generate multipart/form-data boundaries and encoding
- Token injection logic
- Body transformation for POST/PUT requests
- File attachment metadata preparation

**Key Methods:**
```csharp
public string GetAuthToken(HttpMethod method)
  // Returns ReadToken for GET, WriteToken for POST/PUT

public string BuildMultipartContent(string jsonBody, IEnumerable<FileAttachment> files, out string contentType)
  // Creates multipart form data string with proper boundaries
  // Returns the multipart body and sets the Content-Type header value

public string BuildUrlWithToken(string url, HttpMethod method)
  // Injects token into URL for GET requests
```

**Dependencies:** Only .NET base libraries (System, System.IO, System.Text, System.Net.Http)

#### 2. FileAttachment (Simple POCO)
Data transfer object for file information without RestSharp types.

**Properties:**
```csharp
public byte[] Content { get; set; }
public string FileName { get; set; }
public string ParameterName { get; set; }
```

#### 3. BrightcoveAuthenticatorAdapter (Thin adapter)
Minimal shim implementing `IAuthenticator` for Sitecore.RestSharp compatibility.

**Purpose:** Bridge between Sitecore.RestSharp's RestSharp-based interface and our RestSharp-free handler.

**Responsibilities:**
- Implement `IAuthenticator.Authenticate(IRestClient client, IRestRequest request)`
- Extract data from `IRestRequest` (body, files, parameters)
- Delegate to `BrightcoveAuthenticationHandler` for processing
- Apply transformed data back to `IRestRequest`

**Why Separate:** Isolates all RestSharp type references to this single adapter class.

### Authentication Flow

#### Current Flow (RestSharp-dependent)
```
Caller → BrightcoveAthenticator.Authenticate() → Modifies IRestRequest directly
  ├─ GET: Adds token to URL segments
  └─ POST/PUT: Wraps body in multipart/form-data with boundary
```

#### New Flow (RestSharp-isolated)
```
Caller → BrightcoveAuthenticatorAdapter.Authenticate() → Extracts from IRestRequest
  └─ BrightcoveAuthenticationHandler → Processes data (RestSharp-free)
     ├─ GET: Returns token for URL injection
     └─ POST/PUT: Builds multipart content
  └─ Adapter applies results back to IRestRequest
```

## Authentication Logic Details

### GET Requests
1. Extract ReadToken from account item
2. Add as URL segment parameter `{token}`
3. Sitecore.RestSharp config already contains `{token}` placeholders in request URLs

### POST/PUT Requests

**Body wrapping in multipart/form-data:**

1. Find request body parameter (Type = ParameterType.RequestBody)
2. Generate boundary: `-------------------------------{DateTime.Now.Ticks:x}`
3. Wrap JSON body:
```
-------------------------------{boundary}
Content-Disposition: form-data; name="json"

{json body content}


```

4. If files present, append each:
```
-------------------------------{boundary}
Content-Disposition: form-data; name="file"; filename="{filename}";
Content-Type: application/octet-stream

{file bytes}


```

5. Close with footer: `-------------------------------{boundary}--`
6. Update body parameter's Name property to: `multipart/form-data; boundary=-------------------------------{boundary}`

**Encoding:** All string-to-byte conversions use UTF-8

**MemoryStream management:** Use `using` blocks for proper disposal

## File Organization

```
src/Security/
  ├── BrightcoveAuthenticationHandler.cs    (new, RestSharp-free)
  ├── BrightcoveAuthenticatorAdapter.cs     (new, minimal RestSharp)
  ├── FileAttachment.cs                     (new, simple POCO)
  └── BrightcoveAthenticator.cs             (mark [Obsolete], keep for compat)
```

## Backward Compatibility Strategy

### Deprecation Approach
1. Mark `BrightcoveAthenticator` with `[Obsolete]` attribute
2. Message: `"Use BrightcoveAuthenticatorAdapter instead. BrightcoveAthenticator will be removed in a future version."`
3. Keep class functional - internal implementation unchanged
4. External code continues working with deprecation warning

### Internal Updates
Update all connector classes to use `BrightcoveAuthenticatorAdapter`:

**Classes to update:**
- `src/Import/EntityCollectionImporter.cs` (line 21)
- `src/Export/VideoExporter.cs`
- `src/Export/VideoExporterWithInactivate.cs`
- `src/Export/VideoExporterWithDelete.cs`
- `src/Export/PlaylistExporter.cs`
- `src/Upload/VideoUploader.cs`

**Change pattern (consistent across all):**
```csharp
// Before
var authenticator = new BrightcoveAthenticator(accountItem);

// After
var authenticator = new BrightcoveAuthenticatorAdapter(accountItem);
```

**No other changes needed:**
- All files already have `using Sitecore.MediaFramework.Brightcove.Security;`
- Method signatures remain identical
- `RestContext` still receives `IAuthenticator` interface
- Sitecore.RestSharp configuration unchanged

## Error Handling

### Preserve Current Behavior

**Null/missing account fields:**
- No additional validation added
- Tokens passed as-is (API errors if invalid)

**Null request body:**
- Check `if (body != null && body.Value != null)` before processing
- Same as current implementation

**Empty file collection:**
- Check file count before appending file sections
- If zero, skip file multipart section

**Large file uploads:**
- No size limits in authenticator
- Timeout management remains caller's responsibility (e.g., `restRequest.Timeout = 86400000` in VideoUploader)

### What We're NOT Adding
- No new logging (callers use existing `LogHelper` if needed)
- No new validation beyond current behavior
- No retry logic (handled by Sitecore.RestSharp if configured)
- No new exception types (let .NET exceptions bubble up)

### Remove Commented Debug Code
- Current line 70: `//client.Proxy = new WebProxy("http://127.0.0.1:8888");`
- Action: Remove from new implementation

## Testing Strategy

Manual testing against Brightcove API to verify:

1. **Video Import** - GET requests with ReadToken authenticate correctly
2. **Video Upload** - POST with multipart file upload works
3. **Video Export** - POST/PUT with JSON body transformation works
4. **Playlist Import** - GET requests with pagination work
5. **Playlist Export** - POST/PUT with playlist data works

**Test scenarios:**
- Import videos from Brightcove account
- Upload new video file
- Update existing video metadata
- Import playlists
- Export playlist changes

## Dependencies Impact

### No Changes to:
- `packages.config` - RestSharp 104.2.0 and Sitecore.RestSharp 1.1.70 remain
- `Sitecore.RestSharp.Brightcove.config` - Configuration unchanged
- Sitecore.MediaFramework.Brightcove.csproj - No new package references

### New Dependencies:
- None (uses only .NET base libraries in new code)

## Implementation Notes

### Boundary Generation
Use same format as current: `DateTime.Now.Ticks.ToString("x")`  
Prefix: `-------------------------------{ticks_hex}`

### Parameter Mutation
Current code modifies `Parameter.Name` property to set Content-Type header.  
New code must preserve this behavior - update the body parameter's Name property with the multipart content-type string.

### Encoding Consistency
All string-to-byte conversions: `Encoding.UTF8.GetBytes()`

## Migration Path Forward

This design provides a clear path for future complete RestSharp removal:

1. **Phase 1 (This design):** Isolate RestSharp usage, eliminate direct dependency
2. **Phase 2 (Future):** If Sitecore updates Sitecore.RestSharp or provides migration guidance
3. **Phase 3 (Future):** Complete replacement with HttpClient if needed

## Success Criteria

- ✅ All Brightcove API operations work identically to current implementation
- ✅ No direct RestSharp usage in BrightcoveAuthenticationHandler
- ✅ Backward compatible - existing code continues working
- ✅ Security scans no longer flag our code for RestSharp 104.2.0 usage
- ✅ No changes to Sitecore.RestSharp or configuration files
