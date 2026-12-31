import { expect, test, type Page } from "@playwright/test";

const adminEmail = "admin@example.com";
const adminPassword = "1234567890";
const dashboardUrl = "/umbraco/section/settings/dashboard/backoffice-organiser";

interface TreeItem {
    id: string;
    name: string;
    isFolder: boolean;
    hasChildren: boolean;
    parent: { id: string } | null;
}

interface TreeSnapshot {
    root: TreeItem[];
    folders: Record<string, string[]>;
}

async function login(page: Page) {
    await page.goto("/umbraco");
    await expect(page.locator('input[name="username"]')).toBeVisible();
    await page.locator('input[name="username"]').fill(adminEmail);
    await page.locator('input[name="password"]').fill(adminPassword);
    await page.getByRole("button", { name: "Login" }).click();
    await expect(page).toHaveURL(/\/umbraco\/section\/content/);
}

async function createTemplate(page: Page, name: string, alias: string) {
    return await page.evaluate(
        async ({ name, alias }) => {
            const response = await fetch("/umbraco/management/api/v1/template", {
                method: "POST",
                credentials: "include",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    name,
                    alias,
                    content:
                        "@inherits Umbraco.Cms.Web.Common.Views.UmbracoViewPage"
                })
            });
            if (response.status !== 201) {
                throw new Error(`Template create failed: ${response.status} ${await response.text()}`);
            }
            return response.headers.get("umb-generated-resource");
        },
        { name, alias }
    );
}

interface DocumentTypeSeed {
    alias: string;
    name: string;
    isElement?: boolean;
    allowedTemplateId?: string | null;
    compositions?: Array<{ id: string }>;
}

async function createDocumentType(page: Page, seed: DocumentTypeSeed) {
    return await page.evaluate(async (seed) => {
        const response = await fetch("/umbraco/management/api/v1/document-type", {
            method: "POST",
            credentials: "include",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                alias: seed.alias,
                name: seed.name,
                icon: "icon-document",
                isElement: seed.isElement ?? false,
                allowedTemplates: seed.allowedTemplateId ? [{ id: seed.allowedTemplateId }] : [],
                defaultTemplate: seed.allowedTemplateId ? { id: seed.allowedTemplateId } : null,
                parent: null,
                allowedContentTypes: [],
                compositions: (seed.compositions ?? []).map((composition) => ({
                    documentType: { id: composition.id },
                    compositionType: "Composition"
                })),
                properties: []
            })
        });
        if (response.status !== 201) {
            throw new Error(`Document type create failed: ${response.status} ${await response.text()}`);
        }
        return response.headers.get("umb-generated-resource");
    }, seed);
}

async function getTree(page: Page, kind: string): Promise<TreeSnapshot> {
    return await page.evaluate(async (kind) => {
        const rootResponse = await fetch(
            `/umbraco/management/api/v1/tree/${kind}/root?skip=0&take=100`,
            { credentials: "include" }
        );
        if (!rootResponse.ok) {
            throw new Error(`Tree root ${kind} failed: ${rootResponse.status}`);
        }
        const root = await rootResponse.json();
        const folders: Record<string, string[]> = {};
        for (const item of root.items) {
            if (!item.isFolder) {
                continue;
            }
            const childrenResponse = await fetch(
                `/umbraco/management/api/v1/tree/${kind}/children?parentId=${item.id}&skip=0&take=100`,
                { credentials: "include" }
            );
            if (!childrenResponse.ok) {
                throw new Error(`Tree children ${kind}/${item.id} failed: ${childrenResponse.status}`);
            }
            const children = await childrenResponse.json();
            folders[item.name] = children.items.map((child: TreeItem) => child.name);
        }
        return { root: root.items, folders };
    }, kind);
}

function folderNames(tree: TreeSnapshot) {
    return tree.root.filter((item) => item.isFolder).map((item) => item.name);
}

function rootTypeNames(tree: TreeSnapshot) {
    return tree.root.filter((item) => !item.isFolder).map((item) => item.name);
}

test.describe.configure({ mode: "serial" });

test("dashboard shows organisers and cancelling does not move content types", async ({ page }) => {
    await login(page);
    const templateId = await createTemplate(page, "Cancel Page Template", "cancelPageTemplate");
    await createDocumentType(page, {
        alias: "cancelPage",
        name: "Cancel Page",
        allowedTemplateId: templateId
    });

    await page.goto(dashboardUrl);
    const dashboard = page.locator("backoffice-organiser");
    await expect(dashboard).toBeVisible();
    await expect(dashboard.locator("uui-button[label='Content Types']")).toBeVisible();
    await expect(dashboard.locator("uui-button[label='Media Types']")).toBeVisible();
    await expect(dashboard.locator("uui-button[label='Member Types']")).toBeVisible();
    await expect(dashboard.locator("uui-button[label='Data Types']")).toBeVisible();
    await expect(dashboard.getByText("2 Organisers")).toBeVisible();
    await expect(dashboard.locator("uui-button[label='Submit']")).toHaveAttribute("disabled", "");

    await dashboard.locator("uui-button[label='Content Types']").click();
    await expect(dashboard.locator("uui-button[label='Content Types']")).toHaveAttribute("look", "primary");
    await expect(dashboard.locator("uui-button[label='Submit']")).not.toHaveAttribute("disabled", "");

    await dashboard.locator("uui-button[label='Submit']").click();
    const confirmButton = page.locator("uui-modal-dialog uui-button[label='Confirm']");
    const cancelButton = page.locator("uui-modal-dialog uui-button[label='Cancel']");
    await expect(confirmButton).toBeVisible();
    await cancelButton.click();
    await expect(confirmButton).toBeHidden();

    const documentTypes = await getTree(page, "document-type");
    expect(rootTypeNames(documentTypes)).toContain("Cancel Page");
    expect(folderNames(documentTypes)).not.toContain("Pages");
});

test("organising via the dashboard moves content, media, member and data types into folders", async ({ page }) => {
    await login(page);
    const templateId = await createTemplate(page, "Integration Page Template", "integrationPageTemplate");
    const compositionBaseId = await createDocumentType(page, {
        alias: "integrationCompositionBase",
        name: "Integration Composition Base"
    });
    await createDocumentType(page, {
        alias: "integrationCompositionChild",
        name: "Integration Composition Child",
        compositions: compositionBaseId ? [{ id: compositionBaseId }] : []
    });
    await createDocumentType(page, {
        alias: "integrationPage",
        name: "Integration Page",
        allowedTemplateId: templateId
    });
    await createDocumentType(page, {
        alias: "integrationElement",
        name: "Integration Element",
        isElement: true
    });
    await createDocumentType(page, {
        alias: "integrationPlain",
        name: "Integration Plain"
    });

    const before = await getTree(page, "document-type");
    expect(folderNames(before)).not.toContain("Pages");
    expect(folderNames(before)).not.toContain("Compositions");
    expect(folderNames(before)).not.toContain("Element Types");

    await page.goto(dashboardUrl);
    const dashboard = page.locator("backoffice-organiser");
    await expect(dashboard).toBeVisible();

    for (const label of ["Content Types", "Media Types", "Member Types", "Data Types"]) {
        await dashboard.locator(`uui-button[label='${label}']`).click();
    }
    await dashboard.locator("uui-button[label='Submit']").click();
    await page.locator("uui-modal-dialog uui-button[label='Confirm']").click();

    await expect(
        page.locator('uui-toast-notification[color="positive"]').filter({ hasText: "Successfully organised" })
    ).toBeVisible();

    const documentTypes = await getTree(page, "document-type");
    expect(folderNames(documentTypes)).toEqual(expect.arrayContaining(["Pages", "Compositions", "Element Types"]));
    expect(documentTypes.folders["Pages"]).toContain("Integration Page");
    expect(documentTypes.folders["Compositions"]).toContain("Integration Composition Base");
    expect(documentTypes.folders["Element Types"]).toContain("Integration Element");
    expect(rootTypeNames(documentTypes)).toEqual(
        expect.arrayContaining(["Integration Composition Child", "Integration Plain"])
    );

    const dataTypes = await getTree(page, "data-type");
    expect(folderNames(dataTypes)).toEqual(expect.arrayContaining(["📷 Media", "🔒 Internal"]));
    expect(dataTypes.folders["📷 Media"]).toContain("Media Picker");
    expect(dataTypes.folders["🔒 Internal"]).toContain("Text");

    const mediaTypes = await getTree(page, "media-type");
    expect(folderNames(mediaTypes)).toEqual(
        expect.arrayContaining(["Audio", "Image", "Internal", "Text File", "Video"])
    );
    expect(mediaTypes.folders["Image"]).toContain("Image");
    expect(mediaTypes.folders["Internal"]).toEqual(expect.arrayContaining(["File", "Folder"]));

    const memberTypes = await getTree(page, "member-type");
    expect(rootTypeNames(memberTypes)).toContain("Member");
});
