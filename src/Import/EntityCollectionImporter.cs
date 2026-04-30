using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web;

using Sitecore.Data.Items;
using Sitecore.MediaFramework.Brightcove.Entities.Collections;
using Sitecore.MediaFramework.Brightcove.Http;
using Sitecore.MediaFramework.Diagnostics;
using Sitecore.MediaFramework.Import;

namespace Sitecore.MediaFramework.Brightcove.Import
{
  public abstract class EntityCollectionImporter<TEntity> : IImportExecuter
  {
    protected abstract string RequestName { get; }

    public virtual IEnumerable<object> GetData(Item accountItem)
    {
      return this.GetDataAsync(accountItem).GetAwaiter().GetResult();
    }

    public virtual async Task<IEnumerable<object>> GetDataAsync(Item accountItem)
    {
      var authenticator = new BrightcoveHttpAuthenticator(accountItem);

      return await this.GetWithPagingAsync(authenticator);
    }

    protected virtual async Task<IEnumerable<object>> GetWithPagingAsync(BrightcoveHttpAuthenticator authenticator)
    {
      using (var context = new BrightcoveHttpContext(Constants.SitecoreRestSharpService, authenticator))
      {
        var parameters = new List<HttpParameter>();

        var pageNumber = new HttpParameter { Type = HttpParameterType.UrlSegment, Name = "page_number", Value = -1 };

        parameters.Add(pageNumber);

        int totalCount;
        int count = 0;

        do
        {
          pageNumber.Value = (int)pageNumber.Value + 1;

          var temp = await context.ReadAsync<PagedCollection<TEntity>>(this.RequestName, parameters);

          if (temp == null || temp.Data == null || temp.Data.Items == null)
          {
            LogHelper.Warn("Null Result during importing", this);

            throw new HttpException("Http null result");
          }

          totalCount = temp.Data.TotalCount;

          if (temp.Data.Items.Count == 0)
          {
            yield break;
          }

          foreach (TEntity entity in temp.Data.Items)
          {
            yield return entity;
          }

          count += temp.Data.Items.Count;
        }
        while (count < totalCount);
      }
    }
  }
}