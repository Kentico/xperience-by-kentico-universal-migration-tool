using CMS.DataEngine;
using CMS.Websites;
using CMS.Websites.Internal;

using Kentico.Xperience.UMT.Model;

using Microsoft.Extensions.Logging;

namespace Kentico.Xperience.UMT.InfoAdapter;

public class WebsiteChannelAdapter : GenericInfoAdapter<WebsiteChannelInfo>
{
    private readonly IInfoProvider<WebPageScopeInfo> webPageScopeInfoProvider;

    internal WebsiteChannelAdapter(IInfoProvider<WebPageScopeInfo> webPageScopeInfoProvider, ILogger<WebsiteChannelAdapter> logger, GenericInfoAdapterContext adapterContext) : base(logger, adapterContext) => this.webPageScopeInfoProvider = webPageScopeInfoProvider;

    protected override void SetValue(WebsiteChannelInfo current, string propertyName, object? value)
    {
        // When omitting the property on reimport, reflection would coerce it to default (PathPrefix / false) and reset an existing channel's routing mode or primary language prefix
        if (propertyName is nameof(WebsiteChannelInfo.WebsiteChannelLanguageRoutingMode) or nameof(WebsiteChannelInfo.WebsiteChannelPrefixPrimaryLanguageUrls) && value is null)
        {
            return;
        }

        // The primary language prefix is fixed after channel creation (the admin UI and Management API expose it as read-only).
        // Changing the flag alone would not migrate the channel's page URL paths, leaving its routing inconsistent.
        if (propertyName == nameof(WebsiteChannelInfo.WebsiteChannelPrefixPrimaryLanguageUrls)
            && current.WebsiteChannelID > 0
            && value is bool prefixPrimaryLanguageUrls && prefixPrimaryLanguageUrls != current.WebsiteChannelPrefixPrimaryLanguageUrls)
        {
            Logger.LogWarning("Cannot change {Property} of existing website channel '{Channel}' - the setting is fixed at channel creation. Keeping value '{Value}'", propertyName, current.WebsiteChannelGUID, current.WebsiteChannelPrefixPrimaryLanguageUrls);
            return;
        }

        if (propertyName == nameof(WebsiteChannelInfo.WebsiteChannelEmailMarketingFallbackPageGuid))
        {
            // Omitting the property on reimport keeps the existing fallback page; base reflection set would coerce null for the non-nullable Guid info property to Guid.Empty
            if (value is null)
            {
                return;
            }

            // Guid.Empty explicitly clears the fallback page (stored as database NULL)
            if (value is Guid guid && guid == Guid.Empty)
            {
                current.SetValue(propertyName, null);
                return;
            }
        }

        base.SetValue(current, propertyName, value);
    }

    public override void Postprocess(IUmtModel model, BaseInfo baseInfo)
    {
        base.Postprocess(model, baseInfo);

        var autoScopeInfo = webPageScopeInfoProvider.Get().WhereEquals(nameof(WebPageScopeInfo.WebPageScopeWebsiteChannelID), (baseInfo as WebsiteChannelInfo)!.WebsiteChannelID).FirstOrDefault();
        if (autoScopeInfo is not null)
        {
            webPageScopeInfoProvider.Delete(autoScopeInfo);
        }
    }
}
