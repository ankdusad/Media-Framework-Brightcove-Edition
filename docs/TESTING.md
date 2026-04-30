# Manual Testing Guide for RestSharp Removal

## Overview
This document provides manual testing scenarios for the RestSharp to HttpClient migration in the Sitecore Media Framework for Brightcove.

## Prerequisites

### Environment Setup
1. Sitecore instance running with Media Framework installed
2. Brightcove account with valid credentials configured
3. Test videos and playlists available in Brightcove account
4. Access to Sitecore logs for monitoring API calls

### Configuration Check
Before testing, verify:
- Brightcove account item exists in Sitecore with valid:
  - Publisher ID
  - Read Token
  - Write Token
- Media Framework configuration is correct
- HTTP endpoints are configured in XML config files

## Test Scenarios

### 1. Video Import (EntityCollectionImporter)

**Purpose**: Verify that videos can be imported from Brightcove to Sitecore

**Test Steps**:
1. Navigate to Sitecore Media Framework
2. Select Brightcove account item
3. Trigger video import synchronization
4. Observe import process

**Expected Results**:
- Videos are retrieved from Brightcove API
- Video items are created/updated in Sitecore
- Metadata (title, description, tags, etc.) is populated correctly
- No RestSharp-related errors in logs
- HTTP GET requests use BrightcoveHttpContext

**Verify in Logs**:
- Look for successful API calls to Brightcove
- Confirm HttpClient is being used (not RestSharp)
- Check for any timeout or connection issues

**Test Data**:
- Test with small collection (10-20 videos)
- Test with large collection (100+ videos)
- Test with videos containing special characters in metadata

---

### 2. Video Export (VideoExporter)

**Purpose**: Verify that video metadata can be exported from Sitecore to Brightcove

**Test Steps**:
1. Select a video item in Sitecore
2. Modify video metadata (title, description, tags, custom fields)
3. Trigger export to Brightcove
4. Verify changes in Brightcove Studio

**Expected Results**:
- HTTP POST request sent successfully
- Video metadata updated in Brightcove
- Response indicates success
- Sitecore item reflects exported state

**Verify in Logs**:
- Confirm POST request with JSON body
- Check for authentication token in request
- Verify response status code (200 OK)

**Test Cases**:
- Update single field (e.g., title only)
- Update multiple fields
- Add/remove tags
- Update custom fields
- Handle special characters and Unicode

---

### 3. Video Export with Delete (VideoExporterWithDelete)

**Purpose**: Verify that videos can be deleted in Brightcove when removed from Sitecore

**Test Steps**:
1. Select a test video item in Sitecore (use non-production video)
2. Mark item for deletion or trigger delete export
3. Confirm deletion operation
4. Verify video is removed from Brightcove

**Expected Results**:
- HTTP DELETE request sent to Brightcove API
- Video removed from Brightcove account
- Sitecore item reflects deletion state
- No orphaned references remain

**Verify in Logs**:
- Confirm DELETE request to correct endpoint
- Check response status (204 No Content or 200 OK)
- Verify authentication headers present

**Important**:
- Use test videos only
- Do NOT test with production content
- Verify video ID before deletion

---

### 4. Video Export with Inactivate (VideoExporterWithInactivate)

**Purpose**: Verify that videos can be marked as inactive in Brightcove

**Test Steps**:
1. Select an active video in Sitecore
2. Trigger inactivate export
3. Verify video state in Brightcove Studio

**Expected Results**:
- HTTP PUT/POST request sent with state update
- Video marked as inactive in Brightcove
- Video no longer appears in active video lists
- Can be reactivated later

**Verify in Logs**:
- Confirm request contains state field (active: false)
- Check response confirms state change
- Verify authentication successful

**Test Cases**:
- Inactivate single video
- Inactivate multiple videos
- Reactivate previously inactivated video

---

### 5. Playlist Export (PlaylistExporter)

**Purpose**: Verify that playlists can be exported from Sitecore to Brightcove

**Test Steps**:
1. Create or modify a playlist item in Sitecore
2. Add/remove videos from playlist
3. Update playlist metadata (name, description)
4. Trigger playlist export
5. Verify playlist in Brightcove Studio

**Expected Results**:
- HTTP POST request sent with playlist data
- Playlist created/updated in Brightcove
- Video references correctly maintained
- Playlist metadata matches Sitecore item

**Verify in Logs**:
- Confirm JSON payload contains video IDs
- Check playlist type (manual vs. smart)
- Verify response contains playlist ID

**Test Cases**:
- Create new playlist
- Update existing playlist
- Add videos to playlist
- Remove videos from playlist
- Update playlist metadata
- Handle empty playlists

---

### 6. Video Upload (VideoUploader)

**Purpose**: Verify that video files can be uploaded from Sitecore to Brightcove

**Test Steps**:
1. Prepare test video file (MP4, MOV, etc.)
2. Create video item in Sitecore
3. Attach video file to item
4. Trigger video upload
5. Monitor upload progress
6. Verify video in Brightcove Studio

**Expected Results**:
- Multipart/form-data upload succeeds
- Video file transferred completely
- Metadata sent with video file
- Upload progress tracked
- Brightcove processes video successfully
- Video ID returned and stored in Sitecore

**Verify in Logs**:
- Confirm multipart content-type header
- Check file size matches source
- Verify boundary markers in request
- Monitor for timeout on large files
- Check response for video ID

**Test Cases**:
- Small video file (< 10 MB)
- Medium video file (50-100 MB)
- Large video file (> 500 MB)
- Different video formats (MP4, MOV, AVI)
- Video with metadata (title, description, tags)
- Upload with custom fields

---

## Error Scenarios

### Authentication Failures
**Test**: Use invalid tokens

**Expected**:
- 401 Unauthorized response
- Clear error message in logs
- No retry loops
- User-friendly error in Sitecore UI

---

### Network Issues
**Test**: Simulate network interruption

**Expected**:
- Timeout handled gracefully
- Appropriate error logged
- Operation can be retried
- No data corruption

---

### Invalid Data
**Test**: Send malformed JSON or missing required fields

**Expected**:
- 400 Bad Request response
- Validation errors logged
- User notified of specific issue
- No partial updates

---

## Performance Testing

### Load Testing
1. Import 500+ videos in single batch
2. Export multiple playlists simultaneously
3. Upload multiple videos concurrently

**Monitor**:
- Memory usage
- CPU utilization
- Response times
- Connection pool health
- No memory leaks from HttpClient

---

### Long-Running Operations
**Test**: Large video upload (1+ GB)

**Monitor**:
- Upload progress
- Timeout handling
- Connection keep-alive
- No dropped connections

---

## Comparison Testing

### Before/After Validation
If possible, compare with previous RestSharp-based version:

1. **Response Data**: Verify identical API responses
2. **Performance**: Compare execution times
3. **Error Handling**: Ensure parity in error messages
4. **Logging**: Verify similar log output

---

## Logging and Diagnostics

### Key Log Entries to Monitor
- HTTP request method (GET, POST, PUT, DELETE)
- Request URL and parameters
- Authentication token presence (token value should be redacted)
- Request headers (especially Content-Type)
- Response status code
- Response body (for errors)
- Execution time
- Any exceptions or stack traces

### Enable Verbose Logging
For detailed troubleshooting, enable debug logging:
```xml
<log4net>
  <appender name="BrightcoveAppender" type="log4net.Appender.RollingFileAppender">
    <file value="$(dataFolder)/logs/Brightcove.{date}.txt" />
    <appendToFile value="true" />
  </appender>
  <logger name="Sitecore.MediaFramework.Brightcove" additivity="false">
    <level value="DEBUG" />
    <appender-ref ref="BrightcoveAppender" />
  </logger>
</log4net>
```

---

## Troubleshooting

### Common Issues

#### HttpClient Timeout
**Symptom**: Operations fail after 100 seconds

**Solution**: Increase timeout in HttpClient configuration

---

#### Multipart Upload Fails
**Symptom**: Video upload returns 400 Bad Request

**Check**:
- Content-Type header includes boundary
- File content is not corrupted
- File size within Brightcove limits
- Metadata JSON is valid

---

#### Authentication Errors
**Symptom**: 401 Unauthorized on all requests

**Check**:
- Token is valid and not expired
- Token is being sent in correct format
- Publisher ID is correct
- Read vs. Write token used appropriately

---

#### Memory Leaks
**Symptom**: Memory usage grows over time

**Check**:
- HttpClient instances are not recreated per request
- Large responses are streamed, not buffered
- Dispose patterns are followed

---

## Sign-Off Checklist

After completing all tests, verify:

- [ ] All import operations complete successfully
- [ ] All export operations complete successfully
- [ ] Video upload works for various file sizes
- [ ] Authentication works correctly
- [ ] Error handling is appropriate
- [ ] No RestSharp references in stack traces
- [ ] Performance is acceptable
- [ ] No memory leaks detected
- [ ] Logs show HttpClient usage
- [ ] All test scenarios pass

---

## Reporting Issues

When reporting issues, include:
1. Test scenario being executed
2. Steps to reproduce
3. Expected vs. actual behavior
4. Relevant log entries
5. Stack trace (if exception occurred)
6. Sitecore version
7. .NET Framework version
8. Brightcove account details (sanitized)

---

## Rollback Plan

If critical issues are found:
1. Revert to previous branch/commit
2. Document issues found
3. Restore RestSharp packages
4. Downgrade .NET Framework if needed
5. Notify development team

---

## Notes

- **Test Environment**: Always test in non-production environment first
- **Data Backup**: Backup Sitecore database before testing
- **Brightcove Quota**: Be aware of API rate limits
- **Test Credentials**: Use test account tokens, not production
- **Timing**: Allow sufficient time for each test scenario
- **Documentation**: Update this document with findings

---

## Success Criteria

The migration is considered successful when:
1. All test scenarios pass without errors
2. No performance degradation compared to RestSharp version
3. All API operations return expected results
4. Error handling works as expected
5. Logs confirm HttpClient usage throughout
6. No RestSharp dependencies remain in stack traces
7. Memory usage is stable over extended testing period
8. Production-like load testing completes successfully
