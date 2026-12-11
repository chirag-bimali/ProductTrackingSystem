using Microsoft.Playwright;
using Xunit;
using static Microsoft.Playwright.Assertions;

namespace PTS.API.Tests;

public sealed class BrowserFactAttribute : FactAttribute
{
    public BrowserFactAttribute()
    {
        if (
            Environment.GetEnvironmentVariable("PTS_KYC_BROWSER_TESTS") != "1"
            || string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable(ApprovalDatabase.ServerVariable)
            )
        )
            Skip =
                "Enable PTS_KYC_BROWSER_TESTS and configure the disposable PostgreSQL test server.";
    }
}

public sealed class BrowserDatabase : ApprovalDatabase
{
    protected override bool ServeBrowser => true;
}

public sealed class KycBrowserTests(BrowserDatabase database) : IClassFixture<BrowserDatabase>
{
    [BrowserFact]
    public async Task Farmer_and_two_reviewers_complete_transferred_onboarding_in_the_browser()
    {
        using var client = database.Client(null);
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        var page = await browser.NewPageAsync(
            new()
            {
                ViewportSize = new() { Width = 390, Height = 844 },
            }
        );
        page.SetDefaultTimeout(8000);
        await page.GotoAsync(new Uri(client.BaseAddress!, "/kyc/").AbsoluteUri);
        var ownerId = await database.NewOwner("Farmer");
        async Task SignIn(Guid actor)
        {
            await page.GetByLabel("Email", new() { Exact = true })
                .FillAsync(await database.EmailAsync(actor));
            await page.GetByLabel("Password", new() { Exact = true })
                .FillAsync(database.TestPassword);
            await page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true })
                .ClickAsync();
        }
        ILocator Panel(string title) =>
            page.Locator("section")
                .Filter(
                    new()
                    {
                        Has = page.GetByRole(
                            AriaRole.Heading,
                            new() { Name = title, Exact = true }
                        ),
                    }
                );
        async Task Click(string label) =>
            await page.GetByRole(AriaRole.Button, new() { Name = label, Exact = true })
                .ClickAsync();
        async Task OpenApplicant() =>
            await page.GetByRole(
                    AriaRole.Button,
                    new() { NameRegex = new System.Text.RegularExpressions.Regex("माया") }
                )
                .ClickAsync();
        await SignIn(ownerId);
        var p = Panel("Personal KYC");
        var b = Panel("Business KYC");
        await p.GetByLabel("Legal name").FillAsync("माया");
        await p.GetByLabel("Date of birth").FillAsync("1991-10-20");
        await p.GetByLabel("Citizenship number").FillAsync(ownerId.ToString());
        await p.GetByLabel("Municipality").SelectOptionAsync("2");
        await p.GetByLabel("Ward").SelectOptionAsync("2");
        await b.GetByLabel("Business name").FillAsync("Maya Farm");
        await b.GetByLabel("Farm or factory type").FillAsync("Dairy");
        await b.GetByLabel("Municipality").SelectOptionAsync("1");
        await b.GetByLabel("Ward").SelectOptionAsync("1");
        await Click("Save draft");
        await Expect(page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Saved");
        await Click("Sign out");
        await SignIn(ownerId);
        await Expect(p.GetByLabel("Legal name")).ToHaveValueAsync("माया");
        await Click("नेपाली");
        await Expect(
                page.GetByRole(AriaRole.Heading, new() { Name = "व्यक्तिगत केवाईसी", Exact = true })
            )
            .ToBeVisibleAsync();
        await Click("English");
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2ZkAAAAASUVORK5CYII="
        );
        async Task Attach(ILocator row)
        {
            await row.Locator("input[type=file]")
                .SetInputFilesAsync(
                    new FilePayload
                    {
                        Name = "sample.png",
                        MimeType = "image/png",
                        Buffer = png,
                    }
                );
            await Expect(row.GetByRole(AriaRole.Button, new() { Name = "View document" }))
                .ToBeVisibleAsync();
        }
        for (int index = 0; index < 3; index++)
            await Attach(p.Locator(".doc").Nth(index));
        await b.GetByLabel("Proof of Land Use").SelectOptionAsync("LandLease");
        await Attach(b.Locator(".doc"));
        await Click("Submit application");
        await Expect(p.Locator(".status")).ToHaveTextAsync("Awaiting review");
        await Click("Sign out");
        await SignIn(database.Reviewer);
        await OpenApplicant();
        await p.GetByRole(AriaRole.Button, new() { Name = "View document" }).First.ClickAsync();
        await Expect(p.Locator("img.preview")).ToBeVisibleAsync();
        await p.GetByRole(AriaRole.Button, new() { Name = "Approve", Exact = true }).ClickAsync();
        await b.GetByLabel("Reason for rejection").FillAsync("Correct the address");
        await b.GetByRole(AriaRole.Button, new() { Name = "Reject", Exact = true }).ClickAsync();
        await Expect(b.Locator(".status")).ToHaveTextAsync("Correction required");
        await Click("Sign out");
        await SignIn(ownerId);
        await b.GetByLabel("Municipality").SelectOptionAsync("2");
        await b.GetByLabel("Ward").SelectOptionAsync("2");
        await Click("Resubmit correction");
        await Expect(b.Locator(".status")).ToHaveTextAsync("Awaiting review");
        await Click("Sign out");
        await SignIn(database.OtherMunicipality);
        await OpenApplicant();
        await Expect(
                p.GetByRole(AriaRole.Button, new() { Name = "Reject previous personal approval" })
            )
            .ToBeVisibleAsync();
        await Expect(page.GetByText("Correct the address", new() { Exact = true }))
            .ToBeVisibleAsync();
        await Click("नेपाली");
        await Panel("व्यावसायिक केवाईसी")
            .GetByRole(AriaRole.Button, new() { Name = "स्वीकार गर्नुहोस्", Exact = true })
            .ClickAsync();
        await Expect(Panel("व्यावसायिक केवाईसी").Locator(".status")).ToHaveTextAsync("स्वीकृत");
        await Click("English");
        await Click("Sign out");
        await SignIn(ownerId);
        await Expect(page.GetByText("Onboarding complete", new() { Exact = true }))
            .ToBeVisibleAsync();
        await Click("View approved business");
        await Expect(page.GetByRole(AriaRole.Status)).ToContainTextAsync("Maya Farm");
    }
}
