<!-- generated file with tool "Kentico.Xperience.UMT.DocUtils" - edited through template "UmtModel.cshtml" -->
## WebsiteChannelModel
Model represents XbyK WebSiteChannelInfo

Model [discriminator](../UmtModel.md#discriminator): `WebSiteChannel`

|PropertyName|Summary|.NET Type|Notes|
|---|---|---|---|
|WebsiteChannelGUID\*||System.Guid?|[UniqueId](../UmtModel.md#UniqueId)|
|WebsiteChannelChannelGuid\*||System.Guid?|Reference to [ChannelInfo](../References.md#ChannelInfo) on property WebsiteChannelChannelID **required**|
|WebsiteChannelDomain|required for PathPrefix routing, must be null for LanguageDomains routing (domains live in WebsiteChannelDomainOptions configuration)|string?||
|WebsiteChannelHomePage||string?||
|WebsiteChannelPrimaryContentLanguageGuid|required for PathPrefix routing, must be null for LanguageDomains routing (a language-domains channel has no primary language)|System.Guid?|Reference to [ContentLanguageInfo](../References.md#ContentLanguageInfo) on property WebsiteChannelPrimaryContentLanguageID|
|WebsiteChannelDefaultCookieLevel\*||int?||
|WebsiteChannelStoreFormerUrls\*||bool?||
|WebsiteChannelLanguageRoutingMode||CMS.Websites.WebsiteChannelLanguageRoutingMode?||
|WebsiteChannelPrefixPrimaryLanguageUrls|optional, URL paths of the primary content language also start with the language prefix. Applies only to PathPrefix routing, must not be set for LanguageDomains routing. Set at channel creation and fixed afterwards - on reimport of an existing channel a changed value is ignored with a warning|bool?||
|WebsiteChannelEmailMarketingFallbackPageGuid|optional, Guid of the web page used as email marketing fallback page in read-only mode. Null or omitted keeps the current value on reimport, Guid.Empty clears it|System.Guid?||
|[customPropertyName]|custom property defined by created [DataClass](./DataClassModel.md)|.NET type defined by data class field||

<p>*) value is required</p>


### WebSiteChannel Sample
This sample describes how to create class inside XbyK to hold WebSiteChannel language data
```json
{
  "$type": "WebSiteChannel",
  "websiteChannelGUID": "a6ba6fcb-9d05-4abe-afb4-74b153c90db7",
  "websiteChannelChannelGuid": "5322a379-5b5f-4220-9383-8e3115e66cd3",
  "websiteChannelDomain": "websitesamplewebsitedomain.com",
  "websiteChannelHomePage": "home",
  "websiteChannelPrimaryContentLanguageGuid": "f454e93b-5fe9-42a9-b1af-b572234ed9c4",
  "websiteChannelDefaultCookieLevel": 1000,
  "websiteChannelStoreFormerUrls": false,
  "websiteChannelLanguageRoutingMode": 0,
  "websiteChannelEmailMarketingFallbackPageGuid": "6e995319-77e7-475e-9ebb-607bdbf5af9a"
}
```

### WebSiteChannel Sample with language-specific domains
This sample describes how to create a WebSiteChannel that serves each language on its own domain (language-specific domains). Such channel has no database domain and no primary language - the per-language domains are configured in the application's WebsiteChannelDomainOptions
```json
{
  "$type": "WebSiteChannel",
  "websiteChannelGUID": "3a6c4e10-16c1-45d7-88e5-ef6b9c1d24ab",
  "websiteChannelChannelGuid": "0b41bf6e-9d8f-45f0-a9b3-8218ca733fe1",
  "websiteChannelHomePage": "home",
  "websiteChannelDefaultCookieLevel": 1000,
  "websiteChannelStoreFormerUrls": false,
  "websiteChannelLanguageRoutingMode": 1
}
```

### WebSiteChannel Sample with prefixed primary language URLs
This sample describes how to create a path-prefix routed WebSiteChannel whose primary language URLs also start with the language prefix (e.g. /en-us/...). WebsiteChannelPrefixPrimaryLanguageUrls is set at channel creation and cannot be changed afterwards
```json
{
  "$type": "WebSiteChannel",
  "websiteChannelGUID": "9d3e5a27-1b8c-4f06-a4e2-5c7f9b1d0e38",
  "websiteChannelChannelGuid": "c2f7b0d4-6a1e-4e83-9f25-7b4d0e8a3c61",
  "websiteChannelDomain": "websiteprefixedprimarylanguagesample.com",
  "websiteChannelHomePage": "home",
  "websiteChannelPrimaryContentLanguageGuid": "f454e93b-5fe9-42a9-b1af-b572234ed9c4",
  "websiteChannelDefaultCookieLevel": 1000,
  "websiteChannelStoreFormerUrls": true,
  "websiteChannelLanguageRoutingMode": 0,
  "websiteChannelPrefixPrimaryLanguageUrls": true
}
```
