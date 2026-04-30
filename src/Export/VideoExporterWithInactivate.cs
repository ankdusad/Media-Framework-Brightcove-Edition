namespace Sitecore.MediaFramework.Brightcove.Export
{
  using System.Threading.Tasks;
  using Sitecore.MediaFramework.Brightcove.Entities;
  using Sitecore.MediaFramework.Brightcove.Http;
  using Sitecore.MediaFramework.Export;

  public class VideoExporterWithInactivate : VideoExporter
  {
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

      var video = (Video)synchronizer.CreateEntity(operation.Item);

      var inactivatedVideo = new Video
        {
          Id = video.Id,
          ItemState = ItemState.INACTIVE
        };

      var authenticator = new BrightcoveHttpAuthenticator(operation.AccountItem);

      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        var updateData = new PostData("update_video", authenticator, "video", inactivatedVideo);

        await context.UpdateAsync<ResultData<Video>>("update_data", updateData);
      }
    }
  }
}