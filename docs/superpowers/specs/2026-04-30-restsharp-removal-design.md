# RestSharp Removal Design Specification

**Date:** 2026-04-30  
**Project:** Brightcove Connector for Sitecore Media Framework  
**Goal:** Complete removal of RestSharp dependencies for security/compliance requirements

## Executive Summary

Replace RestSharp 104.2.0 and Sitecore.RestSharp 1.1.70 with a custom HTTP layer built on .NET HttpClient. The solution maintains XML-based configuration, provides a similar API surface to minimize code changes, and requires upgrading to .NET Framework 4.7.2 for improved HttpClient support.

## Requirements

- **Primary Goal:** Remove RestSharp and Sitecore.RestSharp entirely (security/compliance)
- **Scope:** Minimal architectural changes - replace HTTP layer only
- **Configuration:** Keep XML-based endpoint configuration
- **Testing:** Manual verification against Brightcove API (no automated tests)
- **.NET Version:** Upgrade to .NET Framework 4.7.2
- **Compatibility:** Can remove Sitecore.RestSharp framework entirely

## Architecture Overview

### High-Level Design

The solution replaces RestSharp/Sitecore.RestSharp with a custom HTTP layer that mirrors the existing RestContext pattern.

**Key Components:**

1. **BrightcoveHttpContext** - Main HTTP client (replaces RestContext)
   - Reads configuration from XML
   - Provides Read/Create/Update/Delete methods
   - Handles authentication, serialization, token replacement

2. **BrightcoveHttpConfig** - Configuration model
   - Parses Sitecore.RestSharp.Brightcove.config
   - Stores base URL, endpoints, token patterns
   - Loaded once at startup, cached in memory

3. **BrightcoveHttpAuthenticator** - Authentication handler
   - Stores PublisherId, ReadToken, WriteToken from account items
   - Applies tokens to requests (GET uses ReadToken, POST/PUT uses WriteToken)
   - Handles multipart/form-data for file uploads

4. **HttpParameter** - Parameter abstraction
   - Replaces RestSharp.Parameter
   - Supports UrlSegment, QueryString, RequestBody types

5. **HttpResponse<T>** - Response wrapper
   - Contains data, status code, success flag, error messages

### Data Flow

```
Importer/Exporter 
  → BrightcoveHttpContext.ReadAsync("endpoint_name", parameters)
  → BrightcoveHttpConfig (lookup endpoint URL template)
  → Replace tokens (URL segments, {timestamp}, {token})
  → BrightcoveHttpAuthenticator (add auth tokens)
  → HttpClient (execute request)
  → Deserialize JSON response with Newtonsoft.Json
  → Return HttpResponse<T>
```

### Key Design Decisions

- Use async/await pattern (requires .NET Framework 4.7.2+ upgrade)
- Maintain XML config compatibility for operations teams
- Single HttpClient instance per context (properly managed)
- Newtonsoft.Json for serialization (already in project)
- No retry logic initially (can be added later)
- Keep synchronous wrapper option (`.GetAwaiter().GetResult()`)

## Component Details

### BrightcoveHttpConfig

**Location:** `src/Http/BrightcoveHttpConfig.cs`

**Responsibilities:**
- Parse Sitecore.RestSharp.Brightcove.config XML file
- Store base URL (`http://api.brightcove.com/services`)
- Store endpoint definitions (name → URL template mapping)
- Provide token replacement for `{timestamp}`

**Key Properties:**
```csharp
public class BrightcoveHttpConfig
{
    public string BaseUrl { get; }
    public Dictionary<string, EndpointConfig> Endpoints { get; }
    
    public static BrightcoveHttpConfig Load(string serviceName);
}

public class EndpointConfig
{
    public string Name { get; set; }
    public string Url { get; set; }
    public string Method { get; set; } // GET, POST, etc.
}
```

**XML Parsing:**
- Uses `System.Xml.Linq` (XDocument)
- Extracts `<baseUrl>` element
- Extracts `<requests>` collection (name, url, method attributes)
- Ignores serializer/handler/token sections (handled in code)

**Loading Strategy:**
- Loaded once at application startup
- Cached in static field for performance
- No runtime reloading (requires app restart to change config)

**Config File Location:**
`src/App_Config/Include/Sitecore.RestSharp.Brightcove.config`

### BrightcoveHttpContext

**Location:** `src/Http/BrightcoveHttpContext.cs`

**API Surface (mirrors RestContext):**
```csharp
public class BrightcoveHttpContext : IDisposable
{
    public BrightcoveHttpContext(string serviceName, BrightcoveHttpAuthenticator authenticator);
    
    public async Task<HttpResponse<T>> ReadAsync<T>(string endpointName, List<HttpParameter> parameters);
    public async Task<HttpResponse<T>> CreateAsync<T>(string endpointName, object body);
    public async Task<HttpResponse<T>> UpdateAsync<T>(string endpointName, object body);
    public async Task<HttpResponse<T>> DeleteAsync<T>(string endpointName, object body);
    
    public void Dispose();
}
```

**Responsibilities:**
- Load configuration for service name
- Build URLs from endpoint templates and parameters
- Apply token replacement ({timestamp}, URL segments)
- Delegate authentication to authenticator
- Execute HTTP requests via HttpClient
- Deserialize JSON responses
- Handle errors and return structured responses

**HttpClient Management:**
- Single HttpClient instance per context
- Default timeout: 120 seconds (2 minutes)
- Properly disposed via IDisposable
- Thread-safe for concurrent requests

### BrightcoveHttpAuthenticator

**Location:** `src/Http/BrightcoveHttpAuthenticator.cs`

**Purpose:** Replaces `IAuthenticator` interface and `BrightcoveAuthenticatorAdapter`

**Constructor:**
```csharp
public BrightcoveHttpAuthenticator(Item accountItem)
{
    PublisherId = accountItem[FieldIDs.Account.PublisherId];
    ReadToken = accountItem[FieldIDs.Account.ReadToken];
    WriteToken = accountItem[FieldIDs.Account.WriteToken];
}
```

**Responsibilities:**
- Store authentication credentials from Sitecore account item
- Apply appropriate token based on HTTP method:
  - GET → ReadToken
  - POST/PUT/DELETE → WriteToken
- Handle multipart/form-data encoding for file uploads
- Reuse existing `BrightcoveAuthenticationHandler.BuildMultipartContent()` logic

**Token Application:**
- Replaces `{token}` placeholder in URL template
- Applied during URL building phase
- No direct HttpClient modification (token in URL for Brightcove API)

### HttpParameter

**Location:** `src/Http/HttpParameter.cs`

**Purpose:** Simple POCO replacing RestSharp.Parameter

```csharp
public class HttpParameter
{
    public HttpParameterType Type { get; set; }
    public string Name { get; set; }
    public object Value { get; set; }
}

public enum HttpParameterType
{
    UrlSegment,    // Replaced in URL template: {page_number} → 0
    QueryString,   // Added to query string (not currently used)
    RequestBody    // JSON body for POST/PUT
}
```

**Usage:**
```csharp
var parameters = new List<HttpParameter>
{
    new HttpParameter 
    { 
        Type = HttpParameterType.UrlSegment, 
        Name = "page_number", 
        Value = 0 
    }
};
```

### HttpResponse<T>

**Location:** `src/Http/HttpResponse.cs`

**Purpose:** Wrap response data with metadata

```csharp
public class HttpResponse<T>
{
    public T Data { get; set; }
    public int StatusCode { get; set; }
    public bool IsSuccessful { get; set; }
    public string ErrorMessage { get; set; }
}
```

**Success Response:**
```csharp
return new HttpResponse<T>
{
    Data = deserializedData,
    StatusCode = 200,
    IsSuccessful = true
};
```

**Error Response:**
```csharp
return new HttpResponse<T>
{
    IsSuccessful = false,
    StatusCode = 401,
    ErrorMessage = "Authentication failed: Invalid token"
};
```

## Configuration & Token Replacement

### XML Configuration Format

The existing config structure remains unchanged:

```xml
<configuration xmlns:patch="http://www.sitecore.net/xmlconfig/">
  <sitecore>
    <Sitecore.RestSharp>
      <service name="mediaframework_brightcove">
        <baseUrl>http://api.brightcove.com/services</baseUrl>
        <requestProvider>
          <requests>
            <read name="read_videos" url="/library?command=find_all_videos&page_number={page_number}&token={token}&fields=...{timestamp}"/>
            <read name="read_playlists" url="/library?command=find_all_playlists&page_number={page_number}&token={token}&{timestamp}"/>
            <create name="update_data" url="/post" method="POST" />
            <update name="update_data" url="/post" method="POST" />
            <delete name="update_data" url="/post" method="POST" />
          </requests>
        </requestProvider>
      </service>
    </Sitecore.RestSharp>
  </sitecore>
</configuration>
```

### Token Types & Replacement

**1. URL Segment Tokens** (e.g., `{page_number}`, `{video_id}`, `{playlist_id}`)
- Replaced from HttpParameter list with Type = UrlSegment
- Direct string replacement in URL template
- Example: `{page_number}` → `0`

**2. Authentication Token** (`{token}`)
- Special handling based on HTTP method
- GET requests → ReadToken
- POST/PUT/DELETE → WriteToken
- Applied by BrightcoveHttpAuthenticator

**3. Dynamic Tokens** (`{timestamp}`)
- Replaced with current Unix timestamp
- Generated at request time
- Example: `{timestamp}` → `1714478400`

### URL Building Process

**Step-by-step example:**

1. **Get endpoint template from config:**
   ```
   /library?command=find_all_videos&page_number={page_number}&token={token}&{timestamp}
   ```

2. **Replace URL segment tokens:**
   ```
   page_number=0
   → /library?command=find_all_videos&page_number=0&token={token}&{timestamp}
   ```

3. **Replace dynamic tokens:**
   ```
   {timestamp} → 1714478400
   → /library?command=find_all_videos&page_number=0&token={token}&1714478400
   ```

4. **Authenticator replaces {token}:**
   ```
   {token} → ReadToken value (abc123...)
   → /library?command=find_all_videos&page_number=0&token=abc123...&1714478400
   ```

5. **Final URL:**
   ```
   http://api.brightcove.com/services/library?command=find_all_videos&page_number=0&token=abc123...&1714478400
   ```

### Config Loading Implementation

```csharp
public static BrightcoveHttpConfig Load(string serviceName)
{
    // Load from App_Config/Include/Sitecore.RestSharp.Brightcove.config
    var configPath = HttpContext.Current.Server.MapPath("~/App_Config/Include/Sitecore.RestSharp.Brightcove.config");
    var doc = XDocument.Load(configPath);
    
    // Find service by name
    var serviceNode = doc.Descendants("service")
        .FirstOrDefault(s => s.Attribute("name")?.Value == serviceName);
    
    // Extract baseUrl
    var baseUrl = serviceNode.Element("baseUrl")?.Value;
    
    // Extract endpoints
    var endpoints = serviceNode.Descendants("read")
        .Concat(serviceNode.Descendants("create"))
        .Concat(serviceNode.Descendants("update"))
        .Concat(serviceNode.Descendants("delete"))
        .Select(e => new EndpointConfig
        {
            Name = e.Attribute("name")?.Value,
            Url = e.Attribute("url")?.Value,
            Method = e.Name.LocalName.ToUpper() // READ → GET, CREATE → POST, etc.
        })
        .ToDictionary(e => e.Name);
    
    return new BrightcoveHttpConfig(baseUrl, endpoints);
}
```

## Migration Strategy

### Files Requiring Changes (8 files)

1. `src/Import/EntityCollectionImporter.cs`
2. `src/Export/VideoExporter.cs`
3. `src/Export/VideoExporterWithInactivate.cs`
4. `src/Export/VideoExporterWithDelete.cs`
5. `src/Export/PlaylistExporter.cs`
6. `src/Upload/VideoUploader.cs`
7. `src/Security/BrightcoveAthenticator.cs` (mark obsolete)
8. `src/Security/BrightcoveAuthenticatorAdapter.cs` (mark obsolete)

### Migration Pattern

**Before (RestSharp):**
```csharp
using Sitecore.RestSharp;
using RestSharp;
using RestSharp.Authenticators;

public virtual IEnumerable<object> GetData(Item accountItem)
{
    var authenticator = new BrightcoveAuthenticatorAdapter(accountItem);
    var context = new RestContext(Constants.SitecoreRestSharpService, authenticator);
    
    var parameters = new List<Parameter>
    {
        new Parameter { Type = ParameterType.UrlSegment, Name = "page_number", Value = 0 }
    };
    
    var response = context.Read<PagedCollection<Video>>("read_videos", parameters);
    return response.Data.Items;
}
```

**After (HttpClient):**
```csharp
using Sitecore.MediaFramework.Brightcove.Http;

public virtual async Task<IEnumerable<object>> GetDataAsync(Item accountItem)
{
    var authenticator = new BrightcoveHttpAuthenticator(accountItem);
    var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator);
    
    var parameters = new List<HttpParameter>
    {
        new HttpParameter { Type = HttpParameterType.UrlSegment, Name = "page_number", Value = 0 }
    };
    
    var response = await context.ReadAsync<PagedCollection<Video>>("read_videos", parameters);
    return response.Data.Items;
}
```

### Change Summary Per File

**Import statements:**
- Remove: `using Sitecore.RestSharp;`
- Remove: `using RestSharp;`
- Remove: `using RestSharp.Authenticators;`
- Add: `using Sitecore.MediaFramework.Brightcove.Http;`

**Type replacements:**
- `RestContext` → `BrightcoveHttpContext`
- `Parameter` → `HttpParameter`
- `ParameterType` → `HttpParameterType`
- `IAuthenticator` → `BrightcoveHttpAuthenticator`
- `BrightcoveAuthenticatorAdapter` → `BrightcoveHttpAuthenticator`

**Method changes:**
- `context.Read<T>()` → `await context.ReadAsync<T>()`
- `context.Create<T>()` → `await context.CreateAsync<T>()`
- `context.Update<T>()` → `await context.UpdateAsync<T>()`
- `context.Delete<T>()` → `await context.DeleteAsync<T>()`

**Method signatures:**
- Add `async` modifier
- Return `Task<>` wrapper
- Add `await` to async calls

### Synchronous Wrapper (for non-async callers)

If containing methods cannot be made async:

```csharp
// Synchronous wrapper
var response = context.ReadAsync<PagedCollection<Video>>("read_videos", parameters)
    .GetAwaiter()
    .GetResult();
```

**Note:** Use sparingly - prefer making the call chain async when possible.

### Constants Update

Keep existing constant name for backward compatibility:

```csharp
// In Constants.cs
public static class Constants
{
    // Keep name, still references same service
    public const string SitecoreRestSharpService = "mediaframework_brightcove";
}
```

## Error Handling & Resilience

### HTTP Status Code Handling

**Success (200-299):**
- Parse response body
- Deserialize to requested type
- Return `HttpResponse<T>` with `IsSuccessful = true`

**Client Errors (400-499):**
- 400 Bad Request → Log error, return error message in response
- 401 Unauthorized → Log "Authentication failed", return error
- 403 Forbidden → Log "Access denied", return error
- 404 Not Found → Return null or empty result (depending on context)
- Other 4xx → Log and return generic client error message

**Server Errors (500-599):**
- Log full error details
- Throw `HttpException` (maintains existing behavior)
- Includes status code and response body in exception

**Network Failures:**
- Timeout → Log "Request timed out", throw exception
- Connection refused → Log "Cannot connect to Brightcove API", throw exception
- DNS failure → Log "Cannot resolve API hostname", throw exception

### Response Handling Implementation

```csharp
public async Task<HttpResponse<T>> ReadAsync<T>(string endpointName, List<HttpParameter> parameters)
{
    HttpResponseMessage response = null;
    try
    {
        // Build URL, execute request
        response = await httpClient.GetAsync(url);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            LogHelper.Warn($"HTTP {response.StatusCode}: {errorBody}", this);
            
            return new HttpResponse<T>
            {
                IsSuccessful = false,
                StatusCode = (int)response.StatusCode,
                ErrorMessage = $"HTTP {response.StatusCode}: {errorBody}"
            };
        }
        
        var jsonContent = await response.Content.ReadAsStringAsync();
        var data = JsonConvert.DeserializeObject<T>(jsonContent);
        
        return new HttpResponse<T>
        {
            Data = data,
            StatusCode = (int)response.StatusCode,
            IsSuccessful = true
        };
    }
    catch (JsonException ex)
    {
        LogHelper.Error("JSON deserialization failed", ex, this);
        return new HttpResponse<T>
        {
            IsSuccessful = false,
            StatusCode = response?.StatusCode ?? 0,
            ErrorMessage = $"Deserialization error: {ex.Message}"
        };
    }
    catch (TaskCanceledException ex)
    {
        LogHelper.Error("Request timed out", ex, this);
        throw new HttpException("Request to Brightcove API timed out");
    }
    catch (HttpRequestException ex)
    {
        LogHelper.Error("HTTP request failed", ex, this);
        throw new HttpException($"Failed to connect to Brightcove API: {ex.Message}");
    }
}
```

### Timeout Configuration

**Default Timeout:** 120 seconds (2 minutes)
- Matches existing RestSharp behavior
- Applied to all standard requests

**Video Upload Timeout:** 24 hours (86,400,000 milliseconds)
- Used by VideoUploader for large file uploads
- Prevents timeout during slow uploads

**Implementation:**
```csharp
// Standard timeout
httpClient.Timeout = TimeSpan.FromSeconds(120);

// Upload timeout (set per-request)
var uploadClient = new HttpClient { Timeout = TimeSpan.FromHours(24) };
```

### Logging Strategy

Use existing `Sitecore.MediaFramework.Diagnostics.LogHelper`:

**Debug Level:**
- Log all HTTP requests: method, URL (without sensitive tokens)
- Example: `"GET http://api.brightcove.com/services/library?command=find_all_videos"`

**Warn Level:**
- HTTP errors (4xx, 5xx): status code, error message, response body
- Example: `"HTTP 401: Authentication failed - Invalid token"`

**Error Level:**
- Exceptions: full stack trace, request details
- Example: `"Request timed out after 120s: GET .../library?command=..."`

**Security Note:**
- Never log full URLs with authentication tokens
- Redact or omit token values from logs

### Null Response Handling

Maintain existing behavior for null/empty responses:

```csharp
if (response == null || response.Data == null)
{
    LogHelper.Warn("Null result during import", this);
    throw new HttpException("HTTP null result");
}
```

This preserves existing error handling in importers/exporters.

### Retry Logic

**Initial Implementation:** No automatic retries

**Rationale:**
- Brightcove API is generally reliable
- Retries complicate state management (especially for POST/PUT operations)
- Can cause duplicate data if retry occurs after successful server processing
- Manual retry by user/scheduler is safer

**Future Enhancement:**
- Can add retry logic later if needed
- Limit to GET requests only (idempotent)
- Exponential backoff strategy
- Max 3 retry attempts

## Authentication & File Upload

### Authentication Flow

**BrightcoveHttpAuthenticator Constructor:**
```csharp
public BrightcoveHttpAuthenticator(Item accountItem)
{
    if (accountItem == null)
        throw new ArgumentNullException(nameof(accountItem));
    
    PublisherId = accountItem[FieldIDs.Account.PublisherId];
    ReadToken = accountItem[FieldIDs.Account.ReadToken];
    WriteToken = accountItem[FieldIDs.Account.WriteToken];
}

public string PublisherId { get; }
public string ReadToken { get; }
public string WriteToken { get; }
```

**Token Selection Logic:**
```csharp
public string GetToken(HttpMethod method)
{
    return method == HttpMethod.Get ? ReadToken : WriteToken;
}
```

**Token Application:**
- Tokens are applied during URL building
- `{token}` placeholder replaced with appropriate token value
- Applied in `BrightcoveHttpContext` before executing request

### File Upload Handling

**VideoUploader Scenario:**
- Uploads video files to Brightcove API
- Uses multipart/form-data encoding
- Includes JSON metadata + binary file content

**Multipart Content Creation:**

```csharp
public async Task<HttpResponse<string>> UploadVideoAsync(
    byte[] fileBytes, 
    string fileName, 
    object videoMetadata)
{
    var jsonBody = JsonConvert.SerializeObject(videoMetadata);
    
    // Create multipart content
    var content = new MultipartFormDataContent();
    
    // Add JSON metadata
    content.Add(new StringContent(jsonBody), "json");
    
    // Add file bytes
    var fileContent = new ByteArrayContent(fileBytes);
    content.Add(fileContent, "file", fileName);
    
    // Create request
    var request = new HttpRequestMessage(HttpMethod.Post, url)
    {
        Content = content
    };
    
    // Extended timeout for large files
    using (var client = new HttpClient { Timeout = TimeSpan.FromHours(24) })
    {
        var response = await client.SendAsync(request);
        // Process response...
    }
}
```

**Reuse Existing Logic:**
- Current `BrightcoveAuthenticationHandler.BuildMultipartContent()` can be adapted
- Already handles boundary generation, file encoding
- Proven logic for multipart/form-data formatting

**File Upload Requirements:**
- Supported formats: mp4, m4v, avi, mkv, flv, mov, wmv, mpeg
- Uses WriteToken for authentication
- 24-hour timeout prevents premature cancellation
- Progress tracking not included (can be added later)

## Dependencies & .NET Framework Upgrade

### NuGet Package Changes

**Remove:**
```xml
<package id="RestSharp" version="104.2.0" targetFramework="net45" />
<package id="Sitecore.RestSharp" version="1.1.70" targetFramework="net45" />
```

**Keep:**
```xml
<package id="Newtonsoft.Json" version="9.0.1" targetFramework="net472" />
<package id="Sitecore.Integration.Common" version="1.0.46" targetFramework="net472" />
```

**Add:**
- None required - HttpClient is built into .NET Framework

**Note:** Update `targetFramework` from `net45` to `net472` in packages.config

### .NET Framework Upgrade

**Current Version:** .NET Framework 4.5  
**Target Version:** .NET Framework 4.7.2

**Upgrade Rationale:**

1. **HttpClient Improvements:**
   - Better async/await support
   - Bug fixes and performance improvements
   - Improved connection pooling

2. **Security:**
   - Better TLS 1.2 support (enabled by default)
   - Security patches not available in 4.5

3. **Compatibility:**
   - Still compatible with Sitecore 10.4
   - No breaking changes for existing code
   - Smooth upgrade path

4. **Modern Patterns:**
   - Better async/await performance
   - Task-based asynchronous pattern (TAP) improvements

**Changes Required:**

**1. Update .csproj:**
```xml
<!-- Before -->
<TargetFrameworkVersion>v4.5</TargetFrameworkVersion>

<!-- After -->
<TargetFrameworkVersion>v4.7.2</TargetFrameworkVersion>
```

**2. Update packages.config:**
```xml
<!-- Before -->
targetFramework="net45"

<!-- After -->
targetFramework="net472"
```

**3. No Code Changes Required:**
- Existing C# code is compatible
- No API breaking changes
- Async/await patterns work better

### Assembly References

**Remove from .csproj:**
- RestSharp.dll reference
- Sitecore.RestSharp.dll reference

**Keep:**
- System.Net.Http (HttpClient)
- Newtonsoft.Json
- All Sitecore assemblies (Sitecore.Kernel, Sitecore.ContentSearch, etc.)

## Configuration File Updates

### Files to Modify

**1. Keep (parse at runtime):**
- `src/App_Config/Include/Sitecore.RestSharp.Brightcove.config`
- Still contains valid endpoint definitions
- BrightcoveHttpConfig reads this file

**2. Update:**
- `src/packages.config` - Remove RestSharp packages, update targetFramework
- `src/Sitecore.MediaFramework.Brightcove.csproj` - Update target framework, remove assembly references

**3. Remove (no longer needed):**
- None - all configs can stay

### Config File Compatibility

**XML Structure (unchanged):**
```xml
<service name="mediaframework_brightcove">
  <baseUrl>http://api.brightcove.com/services</baseUrl>
  <requestProvider>
    <requests>
      <read name="read_videos" url="..."/>
      <create name="update_data" url="/post" method="POST" />
    </requests>
  </requestProvider>
</service>
```

**Parsing Strategy:**
- Extract only what's needed: baseUrl, requests collection
- Ignore: jsonSerializer, handlers, tokens sections
- These were Sitecore.RestSharp-specific and no longer relevant

**Elements BrightcoveHttpConfig Reads:**
- `<baseUrl>` - API base URL
- `<read>` elements - GET endpoints
- `<create>` elements - POST endpoints for creation
- `<update>` elements - POST endpoints for updates
- `<delete>` elements - POST endpoints for deletion

**Elements Ignored:**
- `<jsonSerializer>` - Using Newtonsoft.Json directly in code
- `<handlers>` - Content type handling in code
- `<tokens>` - Token replacement in code

## Implementation Plan

### Phase 1: Core HTTP Infrastructure

**Objective:** Build foundation classes

**Tasks:**
1. Create `/src/Http/` folder structure
2. Implement `HttpParameter` class and `HttpParameterType` enum
3. Implement `HttpResponse<T>` wrapper class
4. Implement `BrightcoveHttpConfig` with XML parsing
5. Write simple test to verify config loading

**Deliverable:** Config file successfully parsed, endpoints loaded

**Files Created:**
- `src/Http/HttpParameter.cs`
- `src/Http/HttpParameterType.cs`
- `src/Http/HttpResponse.cs`
- `src/Http/BrightcoveHttpConfig.cs`
- `src/Http/EndpointConfig.cs`

### Phase 2: HTTP Context & Authentication

**Objective:** Implement HTTP client and authentication

**Tasks:**
6. Implement `BrightcoveHttpContext` class
   - Constructor, config loading
   - URL building with token replacement
   - ReadAsync method
   - CreateAsync/UpdateAsync/DeleteAsync methods
7. Implement `BrightcoveHttpAuthenticator` class
   - Constructor reading account item
   - Token selection logic
   - Token application
8. Add multipart/form-data support for file uploads
9. Manual test with simple GET request to Brightcove API

**Deliverable:** Successful HTTP request to Brightcove API

**Files Created:**
- `src/Http/BrightcoveHttpContext.cs`
- `src/Http/BrightcoveHttpAuthenticator.cs`

### Phase 3: Migration - Import Layer

**Objective:** Replace RestSharp in import layer

**Tasks:**
10. Update `EntityCollectionImporter.cs`
    - Replace using statements
    - Replace RestContext → BrightcoveHttpContext
    - Replace Parameter → HttpParameter
    - Add async/await
11. Test video import manually
12. Test playlist import manually
13. Test tag import manually

**Deliverable:** Import operations work with new HTTP layer

**Files Modified:**
- `src/Import/EntityCollectionImporter.cs`
- `src/Import/VideoCollectionImporter.cs` (inherits changes)
- `src/Import/PlayListCollectionImporter.cs` (inherits changes)
- `src/Import/TagCollectionImporter.cs` (inherits changes)

### Phase 4: Migration - Export Layer

**Objective:** Replace RestSharp in export layer

**Tasks:**
14. Update `VideoExporter.cs`
15. Update `VideoExporterWithInactivate.cs`
16. Update `VideoExporterWithDelete.cs`
17. Update `PlaylistExporter.cs` (all 3 methods: Create/Update/Delete)
18. Test video export operations
19. Test playlist export operations

**Deliverable:** Export operations work with new HTTP layer

**Files Modified:**
- `src/Export/VideoExporter.cs`
- `src/Export/VideoExporterWithInactivate.cs`
- `src/Export/VideoExporterWithDelete.cs`
- `src/Export/PlaylistExporter.cs`

### Phase 5: Migration - Upload Layer

**Objective:** Replace RestSharp in upload layer

**Tasks:**
20. Update `VideoUploader.cs`
    - Implement multipart/form-data upload
    - Extended timeout for large files
21. Test video file upload (small file first, then larger)

**Deliverable:** Video upload works with new HTTP layer

**Files Modified:**
- `src/Upload/VideoUploader.cs`

### Phase 6: Cleanup & Deprecation

**Objective:** Mark old code as obsolete, remove dependencies

**Tasks:**
22. Mark `BrightcoveAthenticator` as `[Obsolete]`
23. Mark `BrightcoveAuthenticatorAdapter` as `[Obsolete]`
24. Remove RestSharp NuGet package from packages.config
25. Remove Sitecore.RestSharp NuGet package from packages.config
26. Remove RestSharp assembly reference from .csproj
27. Remove Sitecore.RestSharp assembly reference from .csproj
28. Update targetFramework to net472 in .csproj
29. Update targetFramework to net472 in packages.config

**Deliverable:** Project builds without RestSharp dependencies

**Files Modified:**
- `src/Security/BrightcoveAthenticator.cs`
- `src/Security/BrightcoveAuthenticatorAdapter.cs`
- `src/packages.config`
- `src/Sitecore.MediaFramework.Brightcove.csproj`

### Phase 7: Build & Verification

**Objective:** Final build and comprehensive testing

**Tasks:**
30. Clean solution
31. Rebuild in Debug mode, fix any compilation errors
32. Rebuild in Release mode
33. Verify no RestSharp references remain (search solution)
34. Check DLL size (should be smaller)
35. Run full manual test suite (see Testing section)

**Deliverable:** Clean build, all tests pass

## Testing & Verification

### Manual Testing Checklist

**Test Environment Required:**
- Sitecore instance with Media Framework installed
- Brightcove account with valid credentials
- Test videos, playlists available in Brightcove

**1. Video Import Test**

Prerequisites:
- Configure Brightcove account in Sitecore
- Ensure ReadToken is valid

Steps:
1. Trigger manual import: Media Framework → Import → Brightcove Videos
2. Verify multiple pages are imported (pagination works)
3. Check imported video items in Sitecore content tree
4. Verify video metadata is correct (name, description, tags, etc.)
5. Check Sitecore logs for any errors

Expected Results:
- All videos imported successfully
- No authentication errors
- Pagination works (page_number token replaced correctly)
- No JSON deserialization errors

**2. Video Export Test**

Prerequisites:
- Create or modify video item in Sitecore
- Ensure WriteToken is valid

Steps:
1. **Create:** Export new video metadata to Brightcove
2. Verify video appears in Brightcove account
3. **Update:** Modify video metadata in Sitecore, export again
4. Verify changes appear in Brightcove
5. Check Sitecore logs for POST request details

Expected Results:
- Video created in Brightcove with correct metadata
- Updates reflected in Brightcove
- WriteToken used for POST requests
- Multipart/form-data encoding works

**3. Video Upload Test**

Prerequisites:
- Prepare test video file (small: <10MB, large: >100MB)
- Ensure WriteToken is valid

Steps:
1. Upload small video file via Sitecore Media Framework
2. Verify video appears in Brightcove account
3. Check upload completes without timeout
4. Upload large video file (if possible)
5. Verify 24-hour timeout doesn't interfere

Expected Results:
- Small file uploads successfully
- Video playable in Brightcove
- Multipart/form-data encoding correct
- No timeout errors

**4. Playlist Import Test**

Prerequisites:
- Playlists exist in Brightcove account
- ReadToken is valid

Steps:
1. Trigger playlist import
2. Verify playlists imported with correct metadata
3. Check pagination works (if > 100 playlists)
4. Verify video references in playlists

Expected Results:
- All playlists imported
- EXPLICIT playlists have correct video IDs
- SMART playlists have correct filter tags
- No pagination errors

**5. Playlist Export Test**

Prerequisites:
- Create/modify playlist in Sitecore
- WriteToken is valid

Steps:
1. **Create:** Export new EXPLICIT playlist
2. Verify playlist created in Brightcove with correct videos
3. **Create:** Export new SMART playlist
4. Verify filter tags correct in Brightcove
5. **Update:** Modify playlist, re-export
6. Verify changes in Brightcove
7. **Delete:** Delete playlist from Sitecore, export
8. Verify playlist deleted from Brightcove

Expected Results:
- Create/Update/Delete operations work
- Both playlist types (EXPLICIT, SMART) handled correctly
- Video IDs and filter tags correct

**6. Error Scenario Tests**

Test error handling:

1. **Invalid Token:**
   - Set incorrect ReadToken
   - Attempt import
   - Verify: 401 error logged, meaningful error message

2. **Network Timeout:**
   - Temporarily block Brightcove API access (firewall/hosts file)
   - Attempt operation
   - Verify: Timeout error logged, exception thrown

3. **Malformed Response:**
   - Not easily testable without mocking
   - Monitor logs during normal testing for any deserialization errors

Expected Results:
- Errors logged with appropriate severity
- Meaningful error messages (not generic "failed")
- Application doesn't crash

### Build Verification

**Clean Build Process:**
1. Close Visual Studio (if open)
2. Delete `bin/` and `obj/` folders
3. Open solution in Visual Studio
4. Restore NuGet packages
5. Build in Debug mode
6. Build in Release mode

**Verification Checklist:**
- ✅ No compilation errors
- ✅ No compilation warnings about RestSharp
- ✅ RestSharp.dll not in bin/ folder
- ✅ Sitecore.RestSharp.dll not in bin/ folder
- ✅ Sitecore.MediaFramework.Brightcove.dll generated
- ✅ DLL size smaller than before (RestSharp removed)

**Search for Remnants:**
```
Search solution for: "RestSharp"
Exclude: /docs/, *.md files

Expected results:
- Only references in obsolete authenticator files
- Config file still named Sitecore.RestSharp.Brightcove.config (intentional)
```

### Post-Deployment Verification

After deploying to test environment:

1. **Scheduled Agents:**
   - Verify `MediaFramework_Import_Brightcove` agent runs successfully
   - Verify `MediaFramework_Cleanup_Brightcove` agent runs successfully
   - Check scheduled task logs

2. **Monitoring:**
   - Monitor Sitecore logs for 24 hours
   - Look for any HTTP errors or exceptions
   - Verify no performance degradation

3. **Rollback Test:**
   - Verify Git branch can be reverted if issues found
   - Document rollback procedure

## Risk Mitigation

### Identified Risks

**1. Async/Await Conversion**

**Risk:** Breaking existing synchronous callers

**Impact:** High - compilation errors, runtime failures

**Mitigation:**
- Use `.GetAwaiter().GetResult()` wrapper where needed
- Make callers async where possible (preferred)
- Test synchronous wrappers don't deadlock

**Example:**
```csharp
// Synchronous caller can use:
var result = context.ReadAsync<T>("endpoint", params)
    .GetAwaiter()
    .GetResult();
```

---

**2. Config Parsing Errors**

**Risk:** Misreading XML structure, missing endpoints

**Impact:** High - application won't start or requests fail

**Mitigation:**
- Test config parser independently first
- Log loaded configuration at startup (debug level)
- Add validation: ensure all required endpoints loaded
- Unit test with sample config file

**Validation Example:**
```csharp
var requiredEndpoints = new[] { "read_videos", "read_playlists", "update_data" };
foreach (var endpoint in requiredEndpoints)
{
    if (!config.Endpoints.ContainsKey(endpoint))
        throw new ConfigurationException($"Missing required endpoint: {endpoint}");
}
```

---

**3. Authentication Breaking**

**Risk:** Token application differs from RestSharp behavior

**Impact:** High - all API calls fail with 401 errors

**Mitigation:**
- Reuse existing `BrightcoveAuthenticationHandler` logic (proven)
- Test GET vs POST token usage separately
- Verify token appears in correct position in URL
- Log URLs (without token values) for debugging

---

**4. URL Encoding Issues**

**Risk:** Different URL encoding than RestSharp

**Impact:** Medium - some API calls fail with malformed URLs

**Mitigation:**
- Use `Uri.EscapeDataString()` for parameter values
- Use `Uri.EscapeUriString()` for full URLs
- Test with special characters in parameters
- Compare encoded URLs with existing RestSharp URLs

---

**5. No Automated Tests**

**Risk:** Regressions not caught before production

**Impact:** High - bugs discovered by users

**Mitigation:**
- Comprehensive manual test plan (documented above)
- Staged rollout (dev → test → staging → production)
- Monitor logs closely after each deployment
- Keep old code available for quick rollback

---

**6. HttpClient Lifecycle**

**Risk:** Improper HttpClient disposal or socket exhaustion

**Impact:** Medium - performance degradation, resource leaks

**Mitigation:**
- Single HttpClient per BrightcoveHttpContext
- Implement IDisposable properly
- Use `using` statements where appropriate
- HttpClient is thread-safe for concurrent requests

---

**7. Timeout Configuration**

**Risk:** Incorrect timeouts causing premature failures

**Impact:** Medium - uploads fail, imports incomplete

**Mitigation:**
- Match existing timeout values (120s default, 24h uploads)
- Test timeout scenarios explicitly
- Document timeout values clearly in code

---

**8. Multipart/Form-Data Encoding**

**Risk:** File upload encoding differs from RestSharp

**Impact:** High - video uploads fail completely

**Mitigation:**
- Reuse existing boundary and encoding logic
- Test with various file sizes and formats
- Compare HTTP request format with existing implementation
- Use Fiddler/Wireshark to inspect actual requests

---

**9. .NET Framework Upgrade**

**Risk:** Breaking changes or compatibility issues

**Impact:** Low - 4.5 to 4.7.2 is generally safe

**Mitigation:**
- 4.7.2 is backward compatible with 4.5
- Test on dev environment first
- Verify Sitecore 10.4 compatibility (documented as compatible)

---

**10. Performance Regression**

**Risk:** HttpClient slower than RestSharp for certain operations

**Impact:** Low - modern HttpClient is generally fast

**Mitigation:**
- Monitor response times during testing
- Compare import/export durations before/after
- HttpClient connection pooling should improve performance

### Rollback Plan

**Git Branch Strategy:**
- Create feature branch: `feature/restsharp-removal`
- Keep `master` unchanged until testing complete
- Can revert by switching branches

**Rollback Procedure:**
1. Identify issue requiring rollback
2. Stop Sitecore application
3. Restore previous DLL from backup
4. Restore packages.config (add RestSharp back)
5. Restore .csproj (change target framework back to 4.5)
6. Rebuild solution
7. Restart Sitecore application
8. Verify functionality restored

**Rollback Decision Criteria:**
- Critical API operations fail
- Data corruption or loss occurs
- Performance severely degraded (>50% slower)
- Unable to resolve issues within 4 hours

**Keep Old Code:**
- Mark `BrightcoveAthenticator` as obsolete, don't delete
- Mark `BrightcoveAuthenticatorAdapter` as obsolete, don't delete
- Allows quick comparison if issues arise
- Can be fully removed in future release after stability confirmed

## Success Criteria

The implementation is successful when all of the following are true:

### Code Quality
1. ✅ All 8 files compile without RestSharp references
2. ✅ No compilation errors or warnings (except obsolete warnings)
3. ✅ Solution builds in both Debug and Release modes
4. ✅ Code follows existing project style and conventions

### Dependency Removal
5. ✅ RestSharp 104.2.0 package removed from packages.config
6. ✅ Sitecore.RestSharp 1.1.70 package removed from packages.config
7. ✅ No RestSharp.dll in bin/ folder after build
8. ✅ No Sitecore.RestSharp.dll in bin/ folder after build

### Functional Testing
9. ✅ Video import completes successfully (pagination works)
10. ✅ Video export/update operations work (Create, Update, Inactivate)
11. ✅ Video file upload works (multipart/form-data encoding correct)
12. ✅ Playlist import completes successfully
13. ✅ Playlist export operations work (Create, Update, Delete)
14. ✅ Both EXPLICIT and SMART playlist types handled correctly

### Authentication & Security
15. ✅ Authentication uses correct tokens (ReadToken for GET, WriteToken for POST/PUT/DELETE)
16. ✅ No security vulnerabilities from old RestSharp version
17. ✅ Tokens not logged in plaintext
18. ✅ 401/403 errors handled gracefully with meaningful messages

### Error Handling
19. ✅ Error handling provides meaningful error messages
20. ✅ HTTP errors logged appropriately (Debug, Warn, Error levels)
21. ✅ Null responses handled without crashes
22. ✅ Network timeout errors logged and thrown correctly

### Configuration
23. ✅ XML configuration file parsed correctly
24. ✅ All endpoint definitions loaded
25. ✅ Token replacement works ({token}, {timestamp}, URL segments)
26. ✅ Config compatibility maintained for operations teams

### Performance
27. ✅ No significant performance regression (import/export times similar)
28. ✅ HttpClient connection pooling working (no socket exhaustion)
29. ✅ Timeouts configured correctly (120s default, 24h for uploads)

### Deployment
30. ✅ Build succeeds in target environment
31. ✅ Scheduled agents continue to run successfully
32. ✅ No errors in Sitecore logs after 24 hours of operation

## Appendix

### File Structure

```
src/
├── Http/                                      [NEW]
│   ├── HttpParameter.cs                       [NEW]
│   ├── HttpParameterType.cs                   [NEW]
│   ├── HttpResponse.cs                        [NEW]
│   ├── BrightcoveHttpConfig.cs                [NEW]
│   ├── EndpointConfig.cs                      [NEW]
│   ├── BrightcoveHttpContext.cs               [NEW]
│   └── BrightcoveHttpAuthenticator.cs         [NEW]
├── Security/
│   ├── BrightcoveAthenticator.cs              [OBSOLETE]
│   ├── BrightcoveAuthenticatorAdapter.cs      [OBSOLETE]
│   ├── BrightcoveAuthenticationHandler.cs     [KEEP - reuse logic]
│   └── FileAttachment.cs                      [KEEP - reuse for uploads]
├── Import/
│   ├── EntityCollectionImporter.cs            [MODIFY]
│   ├── VideoCollectionImporter.cs             [Inherits changes]
│   ├── PlayListCollectionImporter.cs          [Inherits changes]
│   └── TagCollectionImporter.cs               [Inherits changes]
├── Export/
│   ├── VideoExporter.cs                       [MODIFY]
│   ├── VideoExporterWithInactivate.cs         [MODIFY]
│   ├── VideoExporterWithDelete.cs             [MODIFY]
│   └── PlaylistExporter.cs                    [MODIFY]
├── Upload/
│   └── VideoUploader.cs                       [MODIFY]
├── App_Config/Include/
│   └── Sitecore.RestSharp.Brightcove.config   [KEEP - parse at runtime]
├── packages.config                            [MODIFY]
└── Sitecore.MediaFramework.Brightcove.csproj  [MODIFY]
```

### Dependency Graph

```
BrightcoveHttpContext
├── Uses: BrightcoveHttpConfig
├── Uses: BrightcoveHttpAuthenticator
├── Uses: HttpParameter
├── Returns: HttpResponse<T>
└── Uses: System.Net.Http.HttpClient

BrightcoveHttpConfig
├── Parses: Sitecore.RestSharp.Brightcove.config
└── Returns: EndpointConfig dictionary

BrightcoveHttpAuthenticator
├── Reads: Sitecore account item (PublisherId, ReadToken, WriteToken)
└── Reuses: BrightcoveAuthenticationHandler (for multipart encoding)

Importers/Exporters/Uploaders
├── Create: BrightcoveHttpAuthenticator
├── Create: BrightcoveHttpContext
├── Call: ReadAsync/CreateAsync/UpdateAsync/DeleteAsync
└── Receive: HttpResponse<T>
```

### Key Differences from RestSharp

| Aspect | RestSharp | New HttpClient Implementation |
|--------|-----------|-------------------------------|
| **HTTP Library** | RestSharp 104.2.0 | System.Net.Http.HttpClient |
| **Framework** | Sitecore.RestSharp wrapper | Custom BrightcoveHttpContext |
| **Async/Await** | Synchronous methods | Async/await pattern |
| **Configuration** | XML + Sitecore framework | XML parsed by custom code |
| **Authentication** | IAuthenticator interface | BrightcoveHttpAuthenticator class |
| **Parameters** | RestSharp.Parameter | HttpParameter (custom) |
| **Response** | IRestResponse<T> | HttpResponse<T> (custom) |
| **Serialization** | Sitecore.RestSharp serializers | Newtonsoft.Json directly |
| **Token Replacement** | Sitecore.RestSharp tokens | Custom logic in BrightcoveHttpContext |
| **File Upload** | RestSharp file handling | MultipartFormDataContent |
| **.NET Version** | .NET Framework 4.5 | .NET Framework 4.7.2+ |

### Timeline Estimate

**Phase 1:** Core HTTP Infrastructure - 4 hours  
**Phase 2:** HTTP Context & Authentication - 6 hours  
**Phase 3:** Migration - Import Layer - 3 hours  
**Phase 4:** Migration - Export Layer - 4 hours  
**Phase 5:** Migration - Upload Layer - 3 hours  
**Phase 6:** Cleanup & Deprecation - 2 hours  
**Phase 7:** Build & Verification - 4 hours

**Total Estimated Time:** 26 hours (3-4 days)

**Buffer for Issues:** +8 hours (1 day)

**Total with Buffer:** 34 hours (~1 week)

### Related Documents

- Original isolation design: `docs/superpowers/specs/2026-04-30-restsharp-isolation-design.md` (removed)
- Implementation plan: To be created in `docs/superpowers/plans/2026-04-30-restsharp-removal-plan.md`

---

**End of Design Specification**
