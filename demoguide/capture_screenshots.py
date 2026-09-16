"""Capture app and Azure Portal screenshots for the app-service-cosmos-db demo guide.

Run this script interactively when Azure Portal authentication is required:
  python capture_screenshots.py
"""

from __future__ import annotations

from pathlib import Path

from playwright.sync_api import Playwright, sync_playwright


SUBSCRIPTION_ID = "efd64343-6ef4-4926-951f-d3229f38bd76"
TENANT_DOMAIN = "microsoft.onmicrosoft.com"
RESOURCE_GROUP = "rg-appcosmos-dev"

APP_URLS = {
    "production-root-entra-sign-in.png": "https://app-appcosmos-dev-jszg2nbwtgcwg.azurewebsites.net/",
    "staging-root-entra-sign-in.png": "https://app-appcosmos-dev-jszg2nbwtgcwg-staging.azurewebsites.net/",
    "staging-health-live-200.png": "https://app-appcosmos-dev-jszg2nbwtgcwg-staging.azurewebsites.net/health/live",
    "staging-health-ready-200.png": "https://app-appcosmos-dev-jszg2nbwtgcwg-staging.azurewebsites.net/health/ready",
}

PORTAL_URLS = {
    "resource-group-overview.png": (
        "https://ms.portal.azure.com/#@{tenant}/resource/subscriptions/{sub}/"
        "resourceGroups/{rg}/overview"
    ),
    "deployment-history.png": (
        "https://ms.portal.azure.com/#@{tenant}/resource/subscriptions/{sub}/"
        "resourceGroups/{rg}/deployments"
    ),
    "appservice-overview.png": (
        "https://ms.portal.azure.com/#@{tenant}/resource/subscriptions/{sub}/resourceGroups/{rg}/providers/"
        "Microsoft.Web/sites/app-appcosmos-dev-jszg2nbwtgcwg/overview"
    ),
    "cosmos-overview-access-blocked.png": (
        "https://ms.portal.azure.com/#@{tenant}/resource/subscriptions/{sub}/resourceGroups/{rg}/providers/"
        "Microsoft.DocumentDB/databaseAccounts/cosmos-appcosmos-dev-jszg2nbwtgcwg/overview"
    ),
    "keyvault-overview-access-blocked.png": (
        "https://ms.portal.azure.com/#@{tenant}/resource/subscriptions/{sub}/resourceGroups/{rg}/providers/"
        "Microsoft.KeyVault/vaults/kv-appcosmos-dev-jszg2nb/overview"
    ),
    "network-subnets-access-blocked.png": (
        "https://ms.portal.azure.com/#@{tenant}/resource/subscriptions/{sub}/resourceGroups/{rg}/providers/"
        "Microsoft.Network/virtualNetworks/vnet-appcosmos-dev-jszg2nbwtgcwg/subnets"
    ),
    "appinsights-overview-access-blocked.png": (
        "https://ms.portal.azure.com/#@{tenant}/resource/subscriptions/{sub}/resourceGroups/{rg}/providers/"
        "Microsoft.Insights/components/appi-appcosmos-dev-jszg2nbwtgcwg/overview"
    ),
}


def ensure_output_dir() -> Path:
    output_dir = Path(__file__).parent / "images"
    output_dir.mkdir(parents=True, exist_ok=True)
    return output_dir


def capture_all(playwright: Playwright, output_dir: Path) -> None:
    browser = playwright.chromium.launch(headless=False)
    context = browser.new_context(viewport={"width": 1440, "height": 1024})
    page = context.new_page()

    try:
        for filename, url in APP_URLS.items():
            page.goto(url, wait_until="domcontentloaded")
            page.screenshot(path=str(output_dir / filename), full_page=True)

        input(
            "Sign in to Azure Portal in the opened browser, then press Enter to capture portal screenshots..."
        )

        for filename, template_url in PORTAL_URLS.items():
            url = template_url.format(
                tenant=TENANT_DOMAIN,
                sub=SUBSCRIPTION_ID,
                rg=RESOURCE_GROUP,
            )
            page.goto(url, wait_until="domcontentloaded")
            page.screenshot(path=str(output_dir / filename), full_page=True)
    finally:
        context.close()
        browser.close()


def main() -> None:
    output_dir = ensure_output_dir()
    with sync_playwright() as playwright:
        capture_all(playwright, output_dir)
    print(f"Saved screenshots to {output_dir}")


if __name__ == "__main__":
    main()