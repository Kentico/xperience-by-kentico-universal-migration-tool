using Microsoft.Playwright;

using TestAfterMigration.Enums;
using TestAfterMigration.Extensions;
using TestAfterMigration.Helpers;

namespace TestAfterMigration.Tests
{
    public class AdminTestBase
    {
        protected IPlaywright Playwright = null!;
        protected IBrowser Browser = null!;
        protected IBrowserContext Context = null!;
        protected IPage Page = null!;
        protected static string BaseURL => Environment.GetEnvironmentVariable("BASE_URL") ?? "";
        protected static string AdministratorUser => Environment.GetEnvironmentVariable("ADMINISTRATION_USER") ?? "";
        protected static string AdministratorPassword => Environment.GetEnvironmentVariable("ADMINISTRATION_PASSWORD") ?? "";

        private static bool IsCIEnvironment => Environment.GetEnvironmentVariable("CI") == "true";

        [SetUp]
        public async Task Setup()
        {
            Playwright = await Microsoft.Playwright.Playwright.CreateAsync();
            Playwright.Selectors.SetTestIdAttribute("data-testid");
            if (IsCIEnvironment)
            {
                Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
                {
                    Headless = true,
                });

                Context = await Browser.NewContextAsync();

                await Context.Tracing.StartAsync(new()
                {
                    Title = TestContext.CurrentContext.Test.ClassName + "." + TestContext.CurrentContext.Test.Name,
                    Screenshots = true,
                    Snapshots = true,
                    Sources = true
                });
            }
            else
            {
                Browser = await Playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
                {
                    Headless = false,
                });

                Context = await Browser.NewContextAsync();
            }

            Page = await Context.NewPageAsync();
            await LoginAdmin();
        }

        [TearDown]
        public async Task TearDown()
        {
            await Page.CloseAsync();
            if (IsCIEnvironment)
            {
                var failed = TestContext.CurrentContext.Result.Outcome == NUnit.Framework.Interfaces.ResultState.Error
                    || TestContext.CurrentContext.Result.Outcome == NUnit.Framework.Interfaces.ResultState.Failure;
                var traceFileName = $"trace-{Guid.NewGuid():N}.zip";
                await Context.Tracing.StopAsync(new()
                {
                    Path = failed ? Path.Combine(
                        TestContext.CurrentContext.WorkDirectory,
                        "playwright-traces",
                        traceFileName
                    ) : null
                });
            }
            await Browser.CloseAsync();
        }

        protected async Task LoginAdmin()
        {
            await Page.GotoAsync($"{BaseURL}/admin");
            await Debounce();

            if (await Page.Locator("input[name='userName']").IsVisibleAsync())
            {
                await Page.FillAsync("input[name='userName']", AdministratorUser);
                await Page.FillAsync("input[name='password']", AdministratorPassword);
                await Page.ClickAsync("button[type='submit']");
            }
            await Debounce();
        }

        /// <summary>
        /// Consider using <see cref="Debounce"/> after calling this method based on complexity of concrete application page
        /// </summary>
        /// <param name="appName">The name of the application to open</param>
        /// <returns></returns>
        protected async Task OpenAdminApplication(string appName)
        {
            await LoginAdmin();
            await Page.ClickAsync($"a[data-testid='action-tile'][aria-label='{appName}']");
            await Debounce();
        }

        /// <summary>
        /// Opens the application of a website channel. Website channels don't have their own dashboard tiles,
        /// they are listed in the "Website channels" application.
        /// </summary>
        /// <param name="channelDisplayName">The display name of the website channel</param>
        protected async Task OpenWebsiteChannelApplication(string channelDisplayName)
        {
            await OpenAdminApplication("Website channels");
            await Page.GetByTestId("table-cell-ChannelDisplayName")
                .GetByText(channelDisplayName, new LocatorGetByTextOptions { Exact = true })
                .ClickAsync();
            await Debounce();
        }

        protected async Task SelectInAdminFormDropDown(string inputTestID, string[] itemTestIDs)
        {
            await Page.GetByTestId(inputTestID).ClickAsync();
            await Debounce();
            foreach (string itemTestID in itemTestIDs)
            {
                var item = Page.GetByTestId(itemTestID);
                await item.ClickAsync();
            }
        }

        protected async Task<IReadOnlyList<ILocator>> GetTableRows()
        {
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            return await Page.GetByRole(AriaRole.Row).AllAsync();
        }

        protected Task WaitForPageTreeLoaded() => Page.GetByRole(AriaRole.Treeitem).WaitForVisible();

        protected async Task<IEnumerable<PageTreeItem>> GetPageTreeItems(bool rootOnly = false)
        {
            await WaitForPageTreeLoaded();
            return await GetTreeNodeChildren(Page.GetByRole(AriaRole.Treeitem).Nth(0), rootOnly, true);
        }

        protected async Task<IEnumerable<PageTreeItem>> GetPageTreeItemsFlat(bool rootOnly = false) => (await GetPageTreeItems(rootOnly)).SelectMany(x => new PageTreeItem[] { x }.Concat(x.Children));

        /// <remarks>
        /// The page tree is rendered flat: all tree items are siblings and the hierarchy is expressed only by their aria-level.
        /// Children of a node are the items following it with a level one higher, up to the next item with the same or lower level.
        /// </remarks>
        private async Task<IEnumerable<PageTreeItem>> GetTreeNodeChildren(ILocator parentNode, bool rootOnly, bool isChannelRoot)
        {
            var children = new List<PageTreeItem>();
            var expand = parentNode.GetByTestId("tree-item-expand");
            bool scanSubChildren = !isChannelRoot && !rootOnly && await expand.IsVisibleAsync();

            if (!isChannelRoot && !scanSubChildren)
            {
                return children;
            }

            string parentNodeID = (await parentNode.GetAttributeAsync("data-testid-nodeid"))!;
            int parentLevel = int.Parse((await parentNode.GetAttributeAsync("aria-level"))!);

            if (scanSubChildren && await parentNode.GetAttributeAsync("aria-expanded") != "true")
            {
                await expand.ClickAsync();
                await Page.Locator($"[data-testid-nodeid=\"{parentNodeID}\"] + [role='treeitem'][aria-level='{parentLevel + 1}']").WaitForVisible();
                await Debounce();
            }

            bool parentFound = false;
            foreach (var treeItem in await Page.GetByRole(AriaRole.Treeitem).AllAsync())
            {
                string nodeID = (await treeItem.GetAttributeAsync("data-testid-nodeid"))!;
                if (!parentFound)
                {
                    parentFound = nodeID == parentNodeID;
                    continue;
                }

                int level = int.Parse((await treeItem.GetAttributeAsync("aria-level"))!);
                if (level <= parentLevel)
                {
                    break;
                }
                if (level == parentLevel + 1)
                {
                    var item = new PageTreeItem(Page, nodeID);
                    await item.LoadInfo();
                    children.Add(item);
                }
            }

            foreach (var child in children)
            {
                child.Children = await GetTreeNodeChildren(child.Locator, rootOnly, false);
            }
            return children.ToArray();
        }

        /// <summary>
        /// Ensures all page loading processes have ended by monitoring that nothing more happens. 
        /// Duration is at least <paramref name="stableDelayMs"/>, so use only when needed if you
        /// have a lot of tests.
        /// </summary>
        /// <param name="pollDelayMs"></param>
        /// <param name="stableDelayMs"></param>
        /// <returns></returns>
        protected Task Debounce(int pollDelayMs = 100, int stableDelayMs = 500) => Page.Debounce(pollDelayMs, stableDelayMs);

        protected async Task AssertNoEventlogErrors()
        {
            await OpenAdminApplication("Event log");

            var logs = await GetEventLogRowsFirstPage(EventLogSeverity.Error);

            Assert.That(logs.Count == 0);
        }

        private async Task<IReadOnlyList<ILocator>> GetEventLogRowsFirstPage(EventLogSeverity severity)
        {
            if (await Page.GetByText("There are no records to display").CountAsync() != 0)
            {
                return [];
            }
            await SetFilter("type", severity switch { EventLogSeverity.Info => "info", EventLogSeverity.Warning => "warning", EventLogSeverity.Error => "error", _ => throw new NotImplementedException() });

            var rows = await GetTableRows();
            return rows;
        }

        protected async Task SetFilter(string inputTestID, params string[] optionTestID)
        {
            await Page.GetByTestId("filter-button").ClickAsync();

            await SelectInAdminFormDropDown(inputTestID, optionTestID);
            await Page.GetByTestId("submit-button").ClickAsync();

            await Debounce();
        }

        protected async Task SelectTopDropdownLanguage(string languageTitle)
        {
            await Page.GetByTestId("LanguageSelector").ClickAsync();
            await Page.GetByTestId("LanguageSelector").GetByTestId("menu-item").Filter(new LocatorFilterOptions { HasText = languageTitle }).ClickAsync();
            await Debounce();
        }
    }
}
