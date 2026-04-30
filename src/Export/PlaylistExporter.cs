

namespace Sitecore.MediaFramework.Brightcove.Export
{
  using System.Collections.Generic;
  using System.Threading.Tasks;
  using Sitecore.Data.Items;
  using Sitecore.MediaFramework.Brightcove.Entities;
  using Sitecore.MediaFramework.Brightcove.Http;
  using Sitecore.MediaFramework.Export;

  public class PlaylistExporter : ExportExecuterBase
  {
    protected override object Create(ExportOperation operation)
    {
      return this.CreateAsync(operation).GetAwaiter().GetResult();
    }

    protected virtual async Task<object> CreateAsync(ExportOperation operation)
    {
      var synchronizer = MediaFrameworkContext.GetItemSynchronizer(operation.Item);
      if (synchronizer == null)
      {
        return null;
      }

      var playlist = (PlayList)synchronizer.CreateEntity(operation.Item);

      playlist.Id = null;
      playlist.ReferenceId = null;
      playlist.ThumbnailUrl = null;

      //Video ids used only for EXPLICIT playlist.
      //In other case will be used filter tags & tag inclusion
      if (playlist.PlaylistType == PlaylistType.EXPLICIT.ToString())
      {
        playlist.FilterTags = null;
        playlist.TagInclusion = null;
      }
      else
      {
        playlist.VideoIds = null;
      }

      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);

      var updateData = new PostData("create_playlist", authenticator, "playlist", playlist);

      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        var response = await context.CreateAsync<ResultData<string>>("update_data", updateData);

        if (response != null && response.Data != null && !string.IsNullOrEmpty(response.Data.Result))
        {
          //we could not to use existing playlist object because it does not contain all data
          var parameters = new List<HttpParameter>
            {
              new HttpParameter { Type = HttpParameterType.UrlSegment, Name = "playlist_id", Value = response.Data.Result }
            };

          var playlistResponse = await context.ReadAsync<PlayList>("read_playlist_by_id", parameters);

          if (playlistResponse == null || playlistResponse.Data == null)
          {
            playlist.Id = response.Data.Result;
            return playlist;
          }

          return playlistResponse.Data;
        }

        return null;
      }
    }

    protected override void Delete(ExportOperation operation)
    {
      this.DeleteAsync(operation).GetAwaiter().GetResult();
    }

    protected virtual async Task DeleteAsync(ExportOperation operation)
    {
      var synchronizer = MediaFrameworkContext.GetItemSynchronizer(operation.Item);
      if (synchronizer == null)
      {
        return;
      }

      var playlist = (PlayList)synchronizer.CreateEntity(operation.Item);

      var parameters = new Dictionary<string, object>
        {
          { "playlist_id", playlist.Id },
          { "cascade", "true" },
        };

      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);

      var updateData = new PostData("delete_playlist", authenticator, parameters);

      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        await context.DeleteAsync<ResultData<PlayList>>("update_data", updateData);
      }
    }

    protected override object Update(ExportOperation operation)
    {
      return this.UpdateAsync(operation).GetAwaiter().GetResult();
    }

    protected virtual async Task<object> UpdateAsync(ExportOperation operation)
    {
      var synchronizer = MediaFrameworkContext.GetItemSynchronizer(operation.Item);
      if (synchronizer == null)
      {
        return null;
      }

      var playlist = (PlayList)synchronizer.CreateEntity(operation.Item);

      playlist.ReferenceId = null;
      playlist.ThumbnailUrl = null;

      //Video ids used only for EXPLICIT playlist.
      //In other case will be used filter tags & tag inclusion
      if (playlist.PlaylistType == PlaylistType.EXPLICIT.ToString())
      {
        playlist.FilterTags = null;
        playlist.TagInclusion = null;
      }
      else
      {
        playlist.VideoIds = null;
      }

      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);

      var updateData = new PostData("update_playlist", authenticator,"playlist", playlist);

      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        var response = await context.UpdateAsync<ResultData<PlayList>>("update_data", updateData);

        return response != null && response.Data != null ? response.Data.Result : null;
      }
    }

    public override bool IsNew(Item item)
    {
      return item[FieldIDs.MediaElement.Id].Length == 0;
    }
  }
}