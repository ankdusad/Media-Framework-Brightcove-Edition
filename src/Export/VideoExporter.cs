namespace Sitecore.MediaFramework.Brightcove.Export
{
  using System.Threading.Tasks;
  using Sitecore.Data;
  using Sitecore.Data.Items;
  using Sitecore.MediaFramework.Brightcove.Entities;
  using Sitecore.MediaFramework.Brightcove.Http;
  using Sitecore.MediaFramework.Export;

  /// <summary>
  /// Video Exporter
  /// </summary>
  public abstract class VideoExporter : ExportExecuterBase
  {
    /// <summary>
    /// Create
    /// </summary>
    /// <param name="operation"></param>
    /// <returns></returns>
    protected override object Create(ExportOperation operation)
    {
      return null;
    }

    /// <summary>
    /// Update
    /// </summary>
    /// <param name="operation"></param>
    /// <returns></returns>
    protected override object Update(ExportOperation operation)
    {
      return this.UpdateAsync(operation).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Update async
    /// </summary>
    /// <param name="operation"></param>
    /// <returns></returns>
    protected virtual async Task<object> UpdateAsync(ExportOperation operation)
    {
      var synchronizer = MediaFrameworkContext.GetItemSynchronizer(operation.Item);
      if (synchronizer == null)
      {
        return null;
      }

      var video = (Video)synchronizer.CreateEntity(operation.Item);

      video.ThumbnailUrl = null;
      video.CreationDate = null;
      video.VideoStillURL = null;
      video.PublishedDate = null;
      video.PlaysTrailingWeek = null;
      video.PlaysTotal = null;
      video.LastModifiedDate = null;
      video.Length = null;

      if (video.CustomFields != null && video.CustomFields.Count == 0)
      {
        video.CustomFields = null;
      }

      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);

      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        var updateData = new PostData("update_video", authenticator, "video", video);

        var response = await context.UpdateAsync<ResultData<Video>>("update_data", updateData);

        if (response != null && response.Data != null && response.Data.Result != null)
        {
          if (response.Data.Result.CustomFields == null)
          {
            response.Data.Result.CustomFields = video.CustomFields;
          }

          return response.Data.Result;
        }

        return null;
      }
    }

    /// <summary>
    /// Is New
    /// </summary>
    /// <param name="item"></param>
    /// <returns></returns>
    public override bool IsNew(Item item)
    {
      return item[FieldIDs.MediaElement.Id].Length == 0;
    }
  }
}