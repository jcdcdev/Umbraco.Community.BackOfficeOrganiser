import { defineConfig, devices } from "@playwright/test";

const baseURL = "http://127.0.0.1:54813";

export default defineConfig({
    testDir: "./tests",
    testMatch: "**/*.integration.spec.ts",
    outputDir: "./test-results",
    timeout: 90_000,
    expect: { timeout: 15_000 },
    fullyParallel: false,
    forbidOnly: !!process.env.CI,
    retries: 0,
    workers: 1,
    reporter: [["list"]],
    use: {
        baseURL,
        headless: true,
        viewport: { width: 1600, height: 1100 },
        screenshot: "only-on-failure",
        trace: "retain-on-failure"
    },
    projects: [
        {
            name: "chromium",
            use: { ...devices["Desktop Chrome"] }
        }
    ],
    webServer: {
        command:
            "rm -f ../Umbraco.Community.BackOfficeOrganiser.TestSite/umbraco/Data/Umbraco.sqlite.db* && dotnet run --project ../Umbraco.Community.BackOfficeOrganiser.TestSite/Umbraco.Community.BackOfficeOrganiser.TestSite.csproj --no-launch-profile --urls " +
            baseURL,
        url: `${baseURL}/umbraco`,
        reuseExistingServer: false,
        timeout: 180_000,
        env: {
            ...(process.env as Record<string, string>),
            ASPNETCORE_ENVIRONMENT: "Development",
            Umbraco__CMS__ModelsBuilder__ModelsMode: "Nothing",
            BackOfficeOrganiser__ContentTypes__OrganiseOnSave: "false",
            BackOfficeOrganiser__DataTypes__OrganiseOnSave: "false",
            BackOfficeOrganiser__MediaTypes__OrganiseOnSave: "false",
            BackOfficeOrganiser__MemberTypes__OrganiseOnSave: "false",
            uSync__Settings__ExportOnSave: "false"
        }
    }
});
