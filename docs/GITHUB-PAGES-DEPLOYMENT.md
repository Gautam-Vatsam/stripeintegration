# GitHub Pages deployment

This repository deploys the **payment-lifecycle portfolio showcase** from \`site/\` to GitHub Pages. The ASP.NET Core API, Azure Functions project, SQL Server and Stripe webhook receiver are not hosted by GitHub Pages.

## One-time repository setup

1. Open this repository on GitHub.
2. Go to **Settings → Pages**.
3. Under **Build and deployment**, set **Source** to **GitHub Actions**.
4. Save the setting.

The workflow cannot create the initial Pages site itself because the repository-scoped GitHub Actions token does not have repository-administration permission to enable Pages.

## Deploy

After enabling Pages, open **Actions → Deploy Stripe Payment Preview to GitHub Pages → Run workflow**, choose the \`main\` branch, and run it. Future pushes to \`main\` deploy automatically.

Expected preview URL:

https://gautam-vatsam.github.io/stripeintegration/

## Preview vs. payment backend

The page is a static mock-data showcase. Payment creation, refund actions, webhook events and dispute evidence are simulated in browser memory. It does not load Stripe.js, collect card data, call the API, send webhooks or move real money.

The .NET payment API and Functions source remain in the repository. They require a separate runtime and configured Stripe test secrets to run locally; GitHub Pages cannot execute them.
