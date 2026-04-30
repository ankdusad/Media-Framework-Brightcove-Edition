# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

This is the Brightcove Connector for Sitecore Media Framework - a .NET 4.5 library that integrates Brightcove video platform services with Sitecore CMS. The connector enables synchronization, import, export, and playback of Brightcove media content (videos, playlists, tags) within Sitecore.

## Build and Development

### Building the Project

```bash
# Build using MSBuild (typically from Visual Studio Developer Command Prompt)
msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Debug
msbuild src/Sitecore.MediaFramework.Brightcove.csproj /p:Configuration=Release
```

### Post-Build Process

The project has a post-build event that copies build artifacts to the Website directory:
- Assemblies copied to `$(SolutionDir)Website\bin`
- Config files copied to `$(SolutionDir)Website\App_Config\Include`
- JavaScript files copied to `$(SolutionDir)Website\sitecore modules\Web\MediaFramework\js`
- Images copied to `$(SolutionDir)Website\sitecore\shell\Themes\Standard\MediaFramework\Brightcove`

### Dependencies

Key NuGet packages:
- Newtonsoft.Json 9.0.1
- RestSharp 104.2.0
- Sitecore.Integration.Common 1.0.46
- Sitecore.RestSharp 1.1.70

External Sitecore assemblies (referenced from `bin/` directory):
- Sitecore.Kernel
- Sitecore.ContentSearch
- Sitecore.ContentSearch.Linq
- Sitecore.MediaFramework (project reference)

## Architecture

### Core Components

#### Synchronization Layer (`src/Synchronize/`)
- **Synchronizers**: Bidirectional sync between Brightcove API and Sitecore items
  - `VideoSynchronizer` - Syncs video content
  - `PlayListSynchronizer` - Syncs playlists
  - `TagSynchronizer` - Syncs tags/metadata
  - `AssetSynchronizer` - Base synchronizer for media assets
  - `FakePlayerSynchronizer` - Creates player items without API sync
- **EntityCreators** (`EntityCreators/`): Create Sitecore items from Brightcove entities
- **Fallbacks** (`Fallback/`): Handle missing data during synchronization
- **References** (`References/`): Manage item relationships (video-tags, playlist-videos, playlist-filter-tags)

#### Import Layer (`src/Import/`)
- `VideoCollectionImporter` - Bulk video import
- `PlayListCollectionImporter` - Bulk playlist import
- `TagCollectionImporter` - Bulk tag import
- `EntityCollectionImporter` - Base importer with pagination support

#### Export Layer (`src/Export/`)
- `VideoExporter` - Base video export
- `VideoExporterWithInactivate` - Exports videos and marks them inactive instead of deleting
- `VideoExporterWithDelete` - Exports videos with delete capability
- `PlaylistExporter` - Exports playlists to Brightcove

#### Upload Layer (`src/Upload/`)
- `VideoUploader` - Handles video file uploads to Brightcove
- Supports formats: mp4, m4v, avi, mkv, flv, mov, wmv, mpeg

#### Analytics (`src/Analytics/`)
- `VideoEventTrigger` - Tracks video playback analytics
- `PlaylistEventTrigger` - Tracks playlist analytics
- JavaScript integration at `/sitecore modules/Web/MediaFramework/js/Analytics/brightcove.js`

#### Cleanup (`src/Cleanup/`)
- `VideoCleanupExecuter` - Removes orphaned video items
- `PlaylistCleanupExecuter` - Removes orphaned playlist items
- `BrightcoveCleanupExecuter` - Base cleanup executor

#### Security (`src/Security/`)
- `BrightcoveAthenticator` - Custom RestSharp authenticator
  - Uses PublisherId, ReadToken (GET requests), WriteToken (POST/PUT requests)
  - Handles multipart form-data encoding for file uploads

#### Entities (`src/Entities/`)
Data models for Brightcove API:
- `Video` - Video content entity
- `PlayList` - Playlist entity (smart/explicit)
- `Tag` - Tag/category entity
- `Player` - Player configuration
- `Asset` - Base media asset
- `PagedCollection<T>` - Paginated API response wrapper
- Enums: `Economics`, `ItemState`, `PlaylistType`, `PlayerPlaylistType`, `TagInclusion`

#### Indexing (`src/Indexing/Entities/`)
Search result models for Sitecore ContentSearch:
- `VideoSearchResult`
- `PlayListSearchResult`
- `TagSearchResult`
- `AssetSearchResult`

#### Players (`src/Players/`)
- `BrightcovePlayerMarkupGenerator` - Generates HTML markup for embedded Brightcove players

### Configuration System

The module is configured via Sitecore patch config files in `src/App_Config/Include/`:

#### `Sitecore.MediaFramework.Services.Brightcove.config`
Main configuration defining:
- Synchronizer registrations (tag, video, playlist, player)
- Import/export executers
- Cleanup executers
- Player markup generators
- Scheduled agents (runs every 4 hours for import, 8 hours for cleanup)
- Scope execution configurations

#### Template IDs and Field IDs
- `TemplateIDs.cs` - Sitecore template GUIDs
- `FieldIDs.cs` - Sitecore field GUIDs
- `Constants.cs` - Service names and index configuration

### Key Constants

```csharp
// Service name for RestSharp integration
SitecoreRestSharpService = "mediaframework_brightcove"

// ContentSearch index name
IndexName = "mediaframework_brightcove_index"
```

### Brightcove Account Structure

Account items store authentication:
- PublisherId field - Brightcove account ID
- ReadToken field - OAuth token for read operations
- WriteToken field - OAuth token for write operations

### Data Flow

**Import Flow**: Brightcove API → EntityCollectionImporter → Synchronizer → EntityCreator → Sitecore Item

**Export Flow**: Sitecore Item → Exporter → Brightcove API

**Synchronization**: Bidirectional sync using Synchronizers with Fallback handlers for missing data

### Scheduled Tasks

Two scheduled agents run automatically:
- `MediaFramework_Import_Brightcove` - Imports content every 4 hours
- `MediaFramework_Cleanup_Brightcove` - Cleans orphaned items every 8 hours

### Serialization

Sitecore item definitions stored in `./serialization/master/` including:
- Templates at `sitecore/templates/MediaFramework/Brightcove/`
- Settings at `sitecore/system/Modules/Media Framework/`
- Template branches for item creation

## Important Technical Details

### JSON Serialization
Uses `BrightcoveDateConverter` in `src/Json/Converters/` for handling Brightcove's date format

### Playlist Types
- **EXPLICIT** - Manual video selection
- **SMART** - Dynamic based on tag filters

### Video Export Modes
Default configuration uses `VideoExporterWithInactivate`. To enable deletion:
- Uncomment `VideoExporterWithDelete` in config
- Set `deleteParams` (cascade, delete_shares flags)

### RestSharp Service
Uses Sitecore.RestSharp abstraction (not direct RestSharp) configured via `Sitecore.RestSharp.Brightcove.config`

### ContentSearch Index
Custom index `mediaframework_brightcove_index` configured in `Sitecore.ContentSearch.MediaFramework.Brightcove.config`
- Solr example config available: `Sitecore.ContentSearch.Solr.MediaFramework.Brightcove.config.example`

## Working with this Codebase

When modifying synchronization logic, always update:
1. The entity class in `Entities/`
2. The corresponding synchronizer in `Synchronize/`
3. The entity creator in `Synchronize/EntityCreators/`
4. The fallback handler in `Synchronize/Fallback/`

When adding new Brightcove API endpoints, extend the appropriate importer/exporter classes and register them in the Sitecore.MediaFramework.Services.Brightcove.config file.

The authentication is token-based (not OAuth2 client credentials). The `BrightcoveAthenticator` handles multipart/form-data encoding manually for file uploads.
