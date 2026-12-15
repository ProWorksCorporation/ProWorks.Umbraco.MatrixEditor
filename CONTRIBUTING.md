# Contributing

Thanks for helping improve ProWorks Umbraco Matrix Editor. Issues and pull requests are welcome.

## Repository layout

```
src/
  ProWorks.Umbraco.MatrixEditor/          the NuGet package (Razor Class Library)
    Client/                               backoffice UI source (Vite, TypeScript, Lit)
    Models/  PropertyEditors/  Search/  Serialization/  TagHelpers/
  ProWorks.Umbraco.MatrixEditor.Web/      sample Umbraco site that references the package project
    TestSchema/                           seeds demo data types, a document type and content
  ProWorks.Umbraco.MatrixEditor.slnx
tests/
  ProWorks.Umbraco.MatrixEditor.Tests.Unit/     xUnit tests for the C# code
  ProWorks.Umbraco.MatrixEditor.Client.Tests/   Web Test Runner tests for the backoffice code
images/                                   README and Marketplace screenshots, package icon
umbraco-marketplace.json                  Umbraco Marketplace listing
```

The backoffice bundle is built into `src/ProWorks.Umbraco.MatrixEditor/wwwroot/App_Plugins/ProWorks.Umbraco.MatrixEditor/`. That folder is generated and ignored by Git.

## Prerequisites

- .NET 10 SDK
- Node.js 22 or later

## Build the backoffice UI

```bash
cd src/ProWorks.Umbraco.MatrixEditor/Client
npm ci
npm run build      # or: npm run watch
```

## Run the sample site

```bash
dotnet run --project src/ProWorks.Umbraco.MatrixEditor.Web
```

The site installs itself into a local SQLite database on first run and opens at https://localhost:44369. Sign in with the unattended install user from `appsettings.Development.json`. A few "database is reporting as not being available" warnings on the very first run are normal; Umbraco logs them before it creates the database. On first start the `TestSchema` seeder creates:

- a **Price list** data type (typed columns, editors manage rows, caption and footnote)
- a **Plan comparison** data type (checkbox columns, a highlighted column, fixed row labels)
- a **Product page** document type and template that render both with the `<matrix-table>` tag helper
- a **Product range** content item with sample values

Leave `npm run watch` running in the Client folder to pick up UI changes with a browser refresh.

## Run the tests

```bash
# C# unit tests
dotnet test tests/ProWorks.Umbraco.MatrixEditor.Tests.Unit

# Backoffice tests (runs in headless Chromium)
cd tests/ProWorks.Umbraco.MatrixEditor.Client.Tests
npm ci
npx playwright install chromium
npm test
```

The client tests import the real sources from `src/ProWorks.Umbraco.MatrixEditor/Client/src`. To use a Chromium you already have, set `PLAYWRIGHT_CHROMIUM_PATH` to its executable.

## Pull requests

- Keep changes focused and add or update tests for behavior changes.
- Make sure the UI builds and both test suites pass. The Build workflow runs them on every pull request.
- Test in the sample site on Umbraco 17. If your change touches the backoffice, a quick check on Umbraco 18 is appreciated.

## Releasing (maintainers)

Versions follow Umbraco: the major version matches the lowest supported Umbraco major (17.x supports Umbraco 17 and 18).

1. Update `PackageReleaseNotes` in `src/ProWorks.Umbraco.MatrixEditor/ProWorks.Umbraco.MatrixEditor.csproj` and merge to `main`.
2. Tag `main` and push the tag, for example `git tag release-17.0.1` and `git push origin release-17.0.1` (`v17.0.1` also works).
3. Create a GitHub release from the tag. The Release workflow runs the tests, sets the version from the tag (in both the NuGet package and the backoffice `umbraco-package.json`), packs the package and pushes it to nuget.org.
4. The Umbraco Marketplace picks up the new version within a day. To check sooner, validate and sync the package at https://marketplace.umbraco.com/validate.

nuget.org versions can't be replaced. If in doubt, release a prerelease first, such as `release-17.0.1-rc.1`.

Supported Umbraco versions come from the `Umbraco.Cms.Core` range in the package project (currently 17 and 18). Raise the upper bound only after testing on the new major.
