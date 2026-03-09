using BinDay.Api.Models;
using Microsoft.Playwright;

namespace BinDay.Api.Services;

public class BinCollectionService(ILogger<BinCollectionService> logger)
{
    // Keys are substrings matched against actual Guildford bin type names
    // e.g. "Refuse Containers", "Recycling Containers", "Food Containers", "Garden Containers"
    private static readonly Dictionary<string, (string Colour, string Icon)> BinMeta = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Refuse"]    = ("#2d2d2d", "🗑️"),
        ["Recycling"] = ("#007bc7", "♻️"),
        ["Food"]      = ("#6b4226", "🍎"),
        ["Garden"]    = ("#2e7d32", "🌿"),
    };

    public async Task<BinCollectionResult> GetCollectionsAsync(string postcode, string houseNumber)
    {
        try
        {
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true,
                Args = ["--no-sandbox", "--disable-setuid-sandbox"]
            });

            var context = await browser.NewContextAsync(new BrowserNewContextOptions
            {
                UserAgent = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
            });
            var page = await context.NewPageAsync();
            page.SetDefaultTimeout(60_000);

            logger.LogInformation("Navigating to bin collections page");
            await page.GotoAsync("https://my.guildford.gov.uk/customers/s/view-bin-collections");
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 30_000 });
            logger.LogInformation("Page loaded: {Url} — {Title}", page.Url, await page.TitleAsync());

            // Step 1: Fill postcode into the slds-input
            logger.LogInformation("Waiting for postcode input (.slds-input)");
            await page.WaitForSelectorAsync("input.slds-input", new PageWaitForSelectorOptions { Timeout = 30_000 });
            var postcodeInput = page.Locator("input.slds-input").First;
            await postcodeInput.FillAsync(postcode.Trim().ToUpper());
            logger.LogInformation("Filled postcode: {Postcode}", postcode.Trim().ToUpper());

            // Step 2: Press Enter on the first slds-button (same as Python: send_keys(Keys.ENTER))
            var submitBtn = page.Locator("button.slds-button").First;
            await submitBtn.PressAsync("Enter");
            logger.LogInformation("Pressed Enter on slds-button to submit postcode");

            // Step 3: Wait for address results — lightning-base-formatted-text elements
            logger.LogInformation("Waiting for address list (lightning-base-formatted-text)");
            await page.WaitForSelectorAsync("lightning-base-formatted-text",
                new PageWaitForSelectorOptions { Timeout = 30_000 });
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 10_000 });

            // Step 4: Find the address matching the house number
            // The Python uses: //lightning-base-formatted-text[contains(text(), '{house_number}')]
            // then goes: ../../../../preceding-sibling::td//input[@type='radio']
            var addressTexts = await page.Locator("lightning-base-formatted-text").AllAsync();
            logger.LogInformation("Found {Count} lightning-base-formatted-text elements", addressTexts.Count);

            ILocator? targetRadio = null;
            foreach (var addrEl in addressTexts)
            {
                var text = (await addrEl.TextContentAsync() ?? "").Trim();
                logger.LogInformation("  Address text: '{Text}'", text);

                if (!text.Contains(houseNumber, StringComparison.OrdinalIgnoreCase))
                    continue;

                // Traverse: element → td → tr → ... find the radio in the preceding sibling td
                // Python XPath: ../../../../preceding-sibling::td//input[@type='radio']
                // In Playwright: go up to the containing row, find the radio
                targetRadio = addrEl.Locator("xpath=../../../../preceding-sibling::td//input[@type='radio']");
                if (await targetRadio.CountAsync() == 0)
                {
                    // Try going up fewer levels
                    targetRadio = addrEl.Locator("xpath=../../../preceding-sibling::td//input[@type='radio']");
                }
                if (await targetRadio.CountAsync() == 0)
                {
                    // Last resort: find any radio in the same row
                    targetRadio = addrEl.Locator("xpath=ancestor::tr//input[@type='radio']");
                }

                logger.LogInformation("Found matching address '{Text}', clicking radio", text);
                break;
            }

            if (targetRadio == null || await targetRadio.CountAsync() == 0)
            {
                // Fallback: if only one address / no exact match, click first radio
                var firstRadio = page.Locator("input[type='radio']").First;
                if (await firstRadio.CountAsync() > 0)
                {
                    logger.LogInformation("No exact address match for '{HouseNumber}', selecting first radio", houseNumber);
                    targetRadio = firstRadio;
                }
                else
                {
                    return new BinCollectionResult(false, $"No addresses found for postcode '{postcode}'.", null);
                }
            }

            await targetRadio.PressAsync("Space");
            logger.LogInformation("Selected address radio button");

            // Step 5: Click the NEXT button (button[name='NEXT'])
            logger.LogInformation("Waiting for NEXT button");
            await page.WaitForSelectorAsync("button[name='NEXT']", new PageWaitForSelectorOptions { Timeout = 10_000 });
            var nextBtn = page.Locator("button[name='NEXT']").First;
            await nextBtn.PressAsync("Enter");
            logger.LogInformation("Pressed Enter on NEXT button");

            // Step 6: Wait for results — cBinScheduleDisplay then Bin Job div
            logger.LogInformation("Waiting for bin schedule display");
            await page.WaitForSelectorAsync(".cBinScheduleDisplay", new PageWaitForSelectorOptions { Timeout = 30_000 });
            await page.WaitForSelectorAsync("div[title*='Bin Job'], div[title*='Bin'], tr.slds-hint-parent",
                new PageWaitForSelectorOptions { Timeout = 15_000 });
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle, new PageWaitForLoadStateOptions { Timeout = 10_000 });

            // Step 7: Parse results
            // data-label="Bin Job" contains a <strong> with the bin type
            // data-label="Next Collection" contains the date text
            var collections = new List<BinCollection>();
            var rows = await page.Locator("tr.slds-hint-parent").AllAsync();
            logger.LogInformation("Found {Count} result rows", rows.Count);

            foreach (var row in rows)
            {
                var binTypeEl = row.Locator("td[data-label='Bin Job'] strong");
                var dateEl    = row.Locator("td[data-label='Next Collection']");

                var binType = (await binTypeEl.TextContentAsync() ?? "").Trim();
                var dateStr = (await dateEl.TextContentAsync() ?? "").Trim();
                logger.LogInformation("  Row: '{BinType}' / '{Date}'", binType, dateStr);

                if (string.IsNullOrEmpty(binType) || string.IsNullOrEmpty(dateStr))
                    continue;

                var (colour, icon) = ResolveMeta(binType);
                collections.Add(new BinCollection(binType, colour, ParseDate(dateStr), icon));
            }

            if (collections.Count == 0)
            {
                var html = await page.ContentAsync();
                logger.LogWarning("No collections parsed. Page snippet:\n{Html}", html[..Math.Min(3000, html.Length)]);
                return new BinCollectionResult(false, "Could not parse bin data. Check API logs.", null);
            }

            logger.LogInformation("Returning {Count} collections", collections.Count);
            return new BinCollectionResult(true, null, collections);
        }
        catch (TimeoutException ex)
        {
            logger.LogError(ex, "Timeout during scrape");
            return new BinCollectionResult(false, $"Timed out: {ex.Message}", null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during scrape");
            return new BinCollectionResult(false, $"Error: {ex.Message}", null);
        }
    }

    private static (string Colour, string Icon) ResolveMeta(string binType)
    {
        foreach (var (key, value) in BinMeta)
            if (binType.Contains(key, StringComparison.OrdinalIgnoreCase))
                return value;
        return ("#888888", "🪣");
    }

    private static string ParseDate(string raw)
    {
        // Format from the page: "Monday, 10 March" → "%A, %d %B" in Python
        var formats = new[] { "dddd, d MMMM", "dddd, dd MMMM", "d MMMM", "dd MMMM" };
        foreach (var fmt in formats)
        {
            if (DateTime.TryParseExact(raw, fmt,
                System.Globalization.CultureInfo.GetCultureInfo("en-GB"),
                System.Globalization.DateTimeStyles.None, out var dt))
            {
                var year = dt.Month < DateTime.Now.Month ? DateTime.Now.Year + 1 : DateTime.Now.Year;
                return new DateTime(year, dt.Month, dt.Day).ToString("dd/MM/yyyy");
            }
        }
        return raw;
    }
}
