# RestSharp Isolation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace BrightcoveAuthenticator to eliminate direct RestSharp usage while maintaining backward compatibility with Sitecore.RestSharp

**Architecture:** Create a RestSharp-free authentication handler that contains all authentication logic, a thin adapter implementing IAuthenticator for Sitecore.RestSharp compatibility, and deprecate the original BrightcoveAthenticator while updating all internal usages

**Tech Stack:** C# .NET 4.5, Sitecore 10.4, Sitecore.RestSharp 1.1.70, Sitecore Media Framework

---

## File Structure

**New files to create:**
- `src/Security/FileAttachment.cs` - Simple POCO for file data without RestSharp types
- `src/Security/BrightcoveAuthenticationHandler.cs` - RestSharp-free authentication logic
- `src/Security/BrightcoveAuthenticatorAdapter.cs` - Thin IAuthenticator adapter

**Files to modify:**
- `src/Security/BrightcoveAthenticator.cs` - Add [Obsolete] attribute
- `src/Import/EntityCollectionImporter.cs:21` - Switch to new adapter
- `src/Export/VideoExporter.cs:54` - Switch to new adapter
- `src/Export/VideoExporterWithInactivate.cs` - Switch to new adapter
- `src/Export/VideoExporterWithDelete.cs` - Switch to new adapter
- `src/Export/PlaylistExporter.cs:42,88,122` - Switch to new adapter
- `src/Upload/VideoUploader.cs:35` - Switch to new adapter

---

## Task 1: Create FileAttachment POCO

**Files:**
- Create: `src/Security/FileAttachment.cs`

- [ ] **Step 1: Create FileAttachment class**

```csharp
namespace Sitecore.MediaFramework.Brightcove.Security
{
  /// <summary>
  /// Represents a file attachment without RestSharp dependencies
  /// </summary>
  public class FileAttachment
  {
    /// <summary>
    /// Gets or sets the file content bytes
    /// </summary>
    public byte[] Content { get; set; }

    /// <summary>
    /// Gets or sets the file name
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// Gets or sets the parameter name (e.g., "file")
    /// </summary>
    public string ParameterName { get; set; }
  }
}
```

- [ ] **Step 2: Verify compilation**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS - Build succeeded

- [ ] **Step 3: Commit**

```bash
git add src/Security/FileAttachment.cs
git commit -m "feat: add FileAttachment POCO for RestSharp-free file handling"
```

---

## Task 2: Create BrightcoveAuthenticationHandler

**Files:**
- Create: `src/Security/BrightcoveAuthenticationHandler.cs`

- [ ] **Step 1: Create handler class with constructor**

```csharp
namespace Sitecore.MediaFramework.Brightcove.Security
{
  using System;
  using System.Collections.Generic;
  using System.IO;
  using System.Linq;
  using System.Text;
  using Sitecore.Data.Items;

  /// <summary>
  /// Handles Brightcove authentication without RestSharp dependencies
  /// </summary>
  public class BrightcoveAuthenticationHandler
  {
    private readonly string publisherId;
    private readonly string readToken;
    private readonly string writeToken;

    /// <summary>
    /// Initializes a new instance of BrightcoveAuthenticationHandler
    /// </summary>
    /// <param name="accountItem">Sitecore account item containing credentials</param>
    public BrightcoveAuthenticationHandler(Item accountItem)
    {
      this.publisherId = accountItem[FieldIDs.Account.PublisherId];
      this.readToken = accountItem[FieldIDs.Account.ReadToken];
      this.writeToken = accountItem[FieldIDs.Account.WriteToken];
    }

    /// <summary>
    /// Gets the PublisherId
    /// </summary>
    public string PublisherId
    {
      get { return this.publisherId; }
    }

    /// <summary>
    /// Gets the ReadToken
    /// </summary>
    public string ReadToken
    {
      get { return this.readToken; }
    }

    /// <summary>
    /// Gets the WriteToken
    /// </summary>
    public string WriteToken
    {
      get { return this.writeToken; }
    }
  }
}
```

- [ ] **Step 2: Add GetAuthToken method**

Add this method to `BrightcoveAuthenticationHandler` class:

```csharp
    /// <summary>
    /// Gets the appropriate authentication token based on HTTP method
    /// </summary>
    /// <param name="isGetRequest">True if GET request, false for POST/PUT</param>
    /// <returns>ReadToken for GET, WriteToken for POST/PUT</returns>
    public string GetAuthToken(bool isGetRequest)
    {
      return isGetRequest ? this.readToken : this.writeToken;
    }
```

- [ ] **Step 3: Add BuildMultipartContent method**

Add this method to `BrightcoveAuthenticationHandler` class:

```csharp
    /// <summary>
    /// Builds multipart/form-data content for POST/PUT requests
    /// </summary>
    /// <param name="jsonBody">JSON body content</param>
    /// <param name="files">File attachments</param>
    /// <param name="contentType">Output: Content-Type header value</param>
    /// <returns>Multipart content as byte array or string</returns>
    public object BuildMultipartContent(string jsonBody, IEnumerable<FileAttachment> files, out string contentType)
    {
      string boundary = DateTime.Now.Ticks.ToString("x");
      contentType = "multipart/form-data; boundary=-------------------------------" + boundary;

      var fileList = files != null ? files.ToList() : new List<FileAttachment>();

      if (fileList.Count == 0)
      {
        // No files - return string
        string content = GetMultipart(boundary, jsonBody) + GetFooter(boundary);
        return content;
      }
      else
      {
        // Has files - return byte array
        using (MemoryStream ms = new MemoryStream())
        {
          WriteStringTo(ms, GetMultipart(boundary, jsonBody));

          foreach (var file in fileList)
          {
            WriteStringTo(ms, GetMultipartFileHeader(boundary, file.FileName));
            ms.Write(file.Content, 0, file.Content.Length);
            WriteStringTo(ms, "\r\n\r\n");
          }

          WriteStringTo(ms, GetFooter(boundary));

          return ms.ToArray();
        }
      }
    }
```

- [ ] **Step 4: Add private helper methods**

Add these private methods to `BrightcoveAuthenticationHandler` class:

```csharp
    private static void WriteStringTo(Stream stream, string toWrite)
    {
      byte[] bytes = Encoding.UTF8.GetBytes(toWrite);
      stream.Write(bytes, 0, bytes.Length);
    }

    private static string GetFooter(string boundary)
    {
      return string.Format("-------------------------------{0}--\r\n", boundary);
    }

    private static string GetMultipart(string boundary, string value)
    {
      return string.Format("-------------------------------{0}\r\nContent-Disposition: form-data; name=\"json\"\r\n\r\n{1}\r\n\r\n", boundary, value);
    }

    private static string GetMultipartFileHeader(string boundary, string fileName)
    {
      return string.Format("-------------------------------{0}\r\nContent-Disposition: form-data; name=\"file\"; filename=\"{1}\";\r\nContent-Type: application/octet-stream\r\n\r\n", boundary, fileName);
    }
```

- [ ] **Step 5: Verify compilation**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS - Build succeeded

- [ ] **Step 6: Commit**

```bash
git add src/Security/BrightcoveAuthenticationHandler.cs
git commit -m "feat: add BrightcoveAuthenticationHandler without RestSharp dependencies"
```

---

## Task 3: Create BrightcoveAuthenticatorAdapter

**Files:**
- Create: `src/Security/BrightcoveAuthenticatorAdapter.cs`

- [ ] **Step 1: Create adapter class with constructor**

```csharp
namespace Sitecore.MediaFramework.Brightcove.Security
{
  using System.Collections.Generic;
  using System.Linq;
  using Sitecore.Data.Items;
  using RestSharp;
  using RestSharp.Authenticators;

  /// <summary>
  /// Adapter implementing IAuthenticator using BrightcoveAuthenticationHandler
  /// </summary>
  public class BrightcoveAuthenticatorAdapter : IAuthenticator
  {
    private readonly BrightcoveAuthenticationHandler handler;

    /// <summary>
    /// Initializes a new instance of BrightcoveAuthenticatorAdapter
    /// </summary>
    /// <param name="accountItem">Sitecore account item containing credentials</param>
    public BrightcoveAuthenticatorAdapter(Item accountItem)
    {
      this.handler = new BrightcoveAuthenticationHandler(accountItem);
    }

    /// <summary>
    /// Gets the PublisherId
    /// </summary>
    public string PublishedId
    {
      get { return this.handler.PublisherId; }
    }

    /// <summary>
    /// Gets the ReadToken
    /// </summary>
    public string ReadToken
    {
      get { return this.handler.ReadToken; }
    }

    /// <summary>
    /// Gets the WriteToken
    /// </summary>
    public string WriteToken
    {
      get { return this.handler.WriteToken; }
    }
  }
}
```

- [ ] **Step 2: Implement Authenticate method**

Add this method to `BrightcoveAuthenticatorAdapter` class:

```csharp
    /// <summary>
    /// Authenticates the REST request using Brightcove tokens
    /// </summary>
    /// <param name="client">REST client</param>
    /// <param name="request">REST request to authenticate</param>
    public virtual void Authenticate(IRestClient client, IRestRequest request)
    {
      bool isGetRequest = request.Method == Method.GET;

      if (isGetRequest)
      {
        // GET requests: add token to URL segments
        request.AddUrlSegment("token", this.handler.ReadToken);
      }
      else
      {
        // POST/PUT requests: wrap body in multipart/form-data
        var body = request.Parameters.FirstOrDefault(p => p.Type == ParameterType.RequestBody);
        
        if (body != null && body.Value != null)
        {
          // Extract files from request
          List<FileAttachment> files = new List<FileAttachment>();
          foreach (var file in request.Files)
          {
            byte[] fileBytes;
            using (System.IO.MemoryStream ms = new System.IO.MemoryStream())
            {
              file.Writer(ms);
              fileBytes = ms.ToArray();
            }

            files.Add(new FileAttachment
            {
              Content = fileBytes,
              FileName = file.FileName,
              ParameterName = file.Name
            });
          }

          // Build multipart content
          string contentType;
          object multipartContent = this.handler.BuildMultipartContent(
            body.Value.ToString(), 
            files, 
            out contentType
          );

          // Update body parameter
          body.Name = contentType;
          body.Value = multipartContent;

          // Clear files collection (already included in body)
          request.Files.Clear();
        }
      }
    }
```

- [ ] **Step 3: Verify compilation**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS - Build succeeded

- [ ] **Step 4: Commit**

```bash
git add src/Security/BrightcoveAuthenticatorAdapter.cs
git commit -m "feat: add BrightcoveAuthenticatorAdapter implementing IAuthenticator"
```

---

## Task 4: Deprecate BrightcoveAthenticator

**Files:**
- Modify: `src/Security/BrightcoveAthenticator.cs:14`

- [ ] **Step 1: Add Obsolete attribute to class**

Add the attribute above the class declaration at line 14:

```csharp
  [System.Obsolete("Use BrightcoveAuthenticatorAdapter instead. BrightcoveAthenticator will be removed in a future version.")]
  public class BrightcoveAthenticator : IAuthenticator
```

- [ ] **Step 2: Verify compilation with warning**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS with warnings about obsolete usage

- [ ] **Step 3: Commit**

```bash
git add src/Security/BrightcoveAthenticator.cs
git commit -m "deprecate: mark BrightcoveAthenticator as obsolete"
```

---

## Task 5: Update EntityCollectionImporter

**Files:**
- Modify: `src/Import/EntityCollectionImporter.cs:21`

- [ ] **Step 1: Replace authenticator instantiation**

Change line 21 from:
```csharp
      var authenticator = new BrightcoveAthenticator(accountItem);
```

To:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(accountItem);
```

- [ ] **Step 2: Verify compilation without obsolete warnings**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS - No obsolete warnings for EntityCollectionImporter

- [ ] **Step 3: Commit**

```bash
git add src/Import/EntityCollectionImporter.cs
git commit -m "refactor: update EntityCollectionImporter to use BrightcoveAuthenticatorAdapter"
```

---

## Task 6: Update VideoExporter

**Files:**
- Modify: `src/Export/VideoExporter.cs:54`

- [ ] **Step 1: Replace authenticator instantiation**

Change line 54 from:
```csharp
      var authenticator = new BrightcoveAthenticator(operation.AccountItem);
```

To:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);
```

- [ ] **Step 2: Verify compilation without obsolete warnings**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS - No obsolete warnings for VideoExporter

- [ ] **Step 3: Commit**

```bash
git add src/Export/VideoExporter.cs
git commit -m "refactor: update VideoExporter to use BrightcoveAuthenticatorAdapter"
```

---

## Task 7: Update VideoExporterWithInactivate

**Files:**
- Modify: `src/Export/VideoExporterWithInactivate.cs`

- [ ] **Step 1: Find and replace authenticator instantiation**

Locate the line with `new BrightcoveAthenticator(operation.AccountItem)` and change it to:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);
```

- [ ] **Step 2: Verify compilation without obsolete warnings**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS - No obsolete warnings for VideoExporterWithInactivate

- [ ] **Step 3: Commit**

```bash
git add src/Export/VideoExporterWithInactivate.cs
git commit -m "refactor: update VideoExporterWithInactivate to use BrightcoveAuthenticatorAdapter"
```

---

## Task 8: Update VideoExporterWithDelete

**Files:**
- Modify: `src/Export/VideoExporterWithDelete.cs`

- [ ] **Step 1: Find and replace authenticator instantiation**

Locate the line with `new BrightcoveAthenticator(operation.AccountItem)` and change it to:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);
```

- [ ] **Step 2: Verify compilation without obsolete warnings**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS - No obsolete warnings for VideoExporterWithDelete

- [ ] **Step 3: Commit**

```bash
git add src/Export/VideoExporterWithDelete.cs
git commit -m "refactor: update VideoExporterWithDelete to use BrightcoveAuthenticatorAdapter"
```

---

## Task 9: Update PlaylistExporter

**Files:**
- Modify: `src/Export/PlaylistExporter.cs:42,88,122`

- [ ] **Step 1: Replace first authenticator instantiation (line 42)**

Change line 42 from:
```csharp
      var authenticator = new BrightcoveAthenticator(operation.AccountItem);
```

To:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);
```

- [ ] **Step 2: Replace second authenticator instantiation (line 88)**

Change line 88 from:
```csharp
      var authenticator = new BrightcoveAthenticator(operation.AccountItem);
```

To:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);
```

- [ ] **Step 3: Replace third authenticator instantiation (line 122)**

Change line 122 from:
```csharp
      var authenticator = new BrightcoveAthenticator(operation.AccountItem);
```

To:
```csharp
      var authenticator = new BrightcoveAuthenticatorAdapter(operation.AccountItem);
```

- [ ] **Step 4: Verify compilation without obsolete warnings**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS - No obsolete warnings for PlaylistExporter

- [ ] **Step 5: Commit**

```bash
git add src/Export/PlaylistExporter.cs
git commit -m "refactor: update PlaylistExporter to use BrightcoveAuthenticatorAdapter"
```

---

## Task 10: Update VideoUploader

**Files:**
- Modify: `src/Upload/VideoUploader.cs:35`

- [ ] **Step 1: Replace authenticator instantiation**

Change line 35 from:
```csharp
        var authenticator = new BrightcoveAthenticator(accountItem);
```

To:
```csharp
        var authenticator = new BrightcoveAuthenticatorAdapter(accountItem);
```

- [ ] **Step 2: Verify compilation without obsolete warnings**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug`
Expected: SUCCESS - No obsolete warnings for VideoUploader

- [ ] **Step 3: Commit**

```bash
git add src/Upload/VideoUploader.cs
git commit -m "refactor: update VideoUploader to use BrightcoveAuthenticatorAdapter"
```

---

## Task 11: Final Build Verification

**Files:**
- Build: All project files

- [ ] **Step 1: Clean and rebuild entire project**

Run: `msbuild src/Sitecore.MediaFramework.Brightcove.csproj /t:Clean,Build /p:Configuration=Release`
Expected: SUCCESS - Build succeeded with no errors

- [ ] **Step 2: Verify only expected obsolete warning**

Check build output for warnings. Expected: Only warning should be the [Obsolete] attribute declaration itself in BrightcoveAthenticator.cs, no warnings about usage of BrightcoveAthenticator in our code.

- [ ] **Step 3: Verify assembly output**

Check that `src/bin/Sitecore.MediaFramework.Brightcove.dll` was created successfully

- [ ] **Step 4: Final commit**

```bash
git add -A
git commit -m "build: verify RestSharp isolation implementation complete"
```

---

## Testing Checklist

After implementation, perform manual testing against Brightcove API:

### Video Import Test
1. Configure Brightcove account in Sitecore with valid credentials
2. Run manual import for videos: `mediaFramework:ManualImport:Brightcove`
3. Verify videos are imported successfully
4. Check Sitecore logs for any authentication errors

### Video Upload Test
1. Upload a video file through Sitecore Media Framework
2. Verify the video appears in Brightcove account
3. Check that multipart/form-data encoding works correctly

### Video Export Test
1. Modify video metadata in Sitecore
2. Trigger export operation
3. Verify changes appear in Brightcove account
4. Confirm POST request authentication works

### Playlist Import Test
1. Run manual import for playlists
2. Verify playlists with pagination are imported correctly
3. Check GET request authentication with ReadToken

### Playlist Export Test
1. Create or modify a playlist in Sitecore
2. Export to Brightcove
3. Verify playlist data is correctly sent
4. Test both EXPLICIT and SMART playlist types

---

## Success Criteria

- ✅ All code compiles without errors
- ✅ Only obsolete warning is for BrightcoveAthenticator class declaration
- ✅ No direct RestSharp usage in BrightcoveAuthenticationHandler
- ✅ All internal classes use BrightcoveAuthenticatorAdapter
- ✅ BrightcoveAthenticator marked [Obsolete] but functional
- ✅ Manual testing confirms all Brightcove operations work
