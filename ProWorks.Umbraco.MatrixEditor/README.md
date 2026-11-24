# ProWorks Umbraco Matrix Editor

[![NuGet](https://img.shields.io/nuget/v/ProWorks.Umbraco.MatrixEditor)](https://www.nuget.org/packages/ProWorks.Umbraco.MatrixEditor)
[![Umbraco Marketplace](https://img.shields.io/badge/umbraco-marketplace-3544b1)](https://marketplace.umbraco.com/package/proworks.umbraco.matrixeditor)
[![Build](https://github.com/ProWorksCorporation/ProWorks.Umbraco.MatrixEditor/actions/workflows/ci.yml/badge.svg)](https://github.com/ProWorksCorporation/ProWorks.Umbraco.MatrixEditor/actions/workflows/ci.yml)

A table property editor with typed columns, spreadsheet-style editing and accessible frontend output. It started as a port of the Umbraco 7 [MatrixPropEditor](https://github.com/TimGeyssens/MatrixPropEditor) by Tim Geyssens and goes well beyond it.

Supports Umbraco 17 and 18 (tested on 17.7.1 and 18.2.1).

![Editing a matrix in the backoffice](https://raw.githubusercontent.com/ProWorksCorporation/ProWorks.Umbraco.MatrixEditor/main/images/editor.png)

![The matrix-table tag helper output](https://raw.githubusercontent.com/ProWorksCorporation/ProWorks.Umbraco.MatrixEditor/main/images/frontend.png)

- **Typed columns:** text, multi-line text, number, currency, checkbox, date, dropdown and link, each with required, placeholder, default, alignment and highlight options.
- **Spreadsheet-style editing:** paste a range from Excel or Google Sheets, move between cells with the arrow keys, and duplicate, insert, remove and drag-reorder rows. Editors can also add their own columns and row labels.
- **Accessible output:** a `<matrix-table>` tag helper writes a semantic table with a caption, footnote, ✓/✗ for checkboxes, a highlighted column badge and card stacking on mobile.
- **Fits in the backoffice:** cells are validated in the browser and on the server, and the text is searchable in Examine. You get a summary in collection views and block labels, a typed C# model and a clean Delivery API shape. It works inside Block List and Block Grid, and across languages.

## Install

```bash
dotnet add package ProWorks.Umbraco.MatrixEditor
```

Create a data type in **Settings > Data Types** and pick **Matrix**, then define its columns:

![Defining columns on the data type](https://raw.githubusercontent.com/ProWorksCorporation/ProWorks.Umbraco.MatrixEditor/main/images/columns.png)

## Data type settings

| Setting | Alias | What it does |
| --- | --- | --- |
| Columns | `columns` | The column list. Each column has a label, a type and options (below). Drag to reorder. |
| Number of rows | `rows` | Fixed row count, or the starting count when editors manage rows. |
| Editors can manage rows | `manageRows` | Add, duplicate, remove and reorder rows, and paste extra rows. |
| Minimum rows / Maximum rows | `minRows` / `maxRows` | Limits when managing rows. `0` means no limit. |
| Editors can add columns | `manageColumns` | Editors can add their own text columns after the configured ones. |
| Show row labels | `showRowLabels` | A label at the start of each row. |
| Editors can edit row labels | `editableRowLabels` | Labels are stored per row, so editors can type them and they move with the row. |
| Row labels | `rowLabels` | Labels by position (or the starting labels when editors can edit them). |
| Caption and footnote | `allowCaption` | Editors can add a table title and fine print. |

### Column options

| Option | Notes |
| --- | --- |
| Type | `text`, `textarea`, `number`, `currency`, `checkbox`, `date`, `dropdown`, `link` |
| Required | Enforced on every row that has content. |
| Highlight | Marks a featured column, such as a recommended plan. |
| Alignment | Automatic by default (numbers at the end, checkboxes centered). |
| Placeholder, Default for new rows | Defaults fill new rows. They are saved once the editor changes the matrix. |
| Options | Dropdown choices, one per line. |
| Currency code | ISO code for currency columns, for example `USD`. |
| Key | A stable ID generated for each column. Values are stored against it, so renaming a column is safe. |

## Editing tips

- **Paste:** copy a range in Excel, Google Sheets or Numbers and paste it into any cell. Values are converted to each column's type (`$1,234.50` becomes `1234.5`, `yes` ticks a checkbox, `Jan 5, 2026` becomes a date, dropdown text matches case-insensitively). A header row that matches the column labels is skipped. Extra rows are added if allowed, and anything that doesn't fit is reported.
- **Keyboard:** the arrow keys move between cells (left and right move once the caret reaches the edge of the text). Enter moves down, Shift+Enter moves up, and Ctrl/⌘+Enter inserts a row below.
- **Validation:** invalid cells are outlined, and the problems are listed under the grid. The server runs the same checks, so API and import writes are validated too.

## Rendering

### Tag helper

```cshtml
@addTagHelper *, ProWorks.Umbraco.MatrixEditor

<matrix-table matrix="Model.Pricing" highlight-label="Recommended" date-format="d MMM yyyy" />
```

| Attribute | Default | Description |
| --- | --- | --- |
| `matrix` | | The `Matrix` value. Nothing is rendered when it has no values. |
| `caption` | editor's caption | Overrides the caption. |
| `caption-visually-hidden` | `false` | Keeps the caption for screen readers only. |
| `stack-on-mobile` | `true` | Shows rows as cards when the table has less than 40em of space (its container, not the window), with ARIA roles so it is still announced as a table. |
| `include-styles` | `true` | Links `/App_Plugins/ProWorks.Umbraco.MatrixEditor/matrix-table.css` once per page. Set `false` to use your own CSS. |
| `checkmarks` | `true` | Checkbox cells show ✓/✗ with "Yes"/"No" for screen readers. |
| `true-text` / `false-text` | `Yes` / `No` | Text for checkbox values. |
| `highlight-label` | | Badge text in highlighted column headings. |
| `date-format` | culture short date | .NET date format. |
| `culture` | current culture | Culture for numbers, currency and dates. |
| `empty-text` | | Text for empty cells. |
| `class` | | Extra classes on the wrapper. |

On narrow screens, or in a narrow column, each row becomes a labelled card:

<img src="https://raw.githubusercontent.com/ProWorksCorporation/ProWorks.Umbraco.MatrixEditor/main/images/mobile.png" alt="Rows stacked as cards on a phone" width="320">

The stylesheet uses CSS custom properties (`--matrix-border`, `--matrix-header-bg`, `--matrix-highlight-bg`, `--matrix-badge-bg` and others) so you can theme it without replacing it.

### C# model

`Model.Value<Matrix>("alias")` (or the ModelsBuilder property) returns a `Matrix`:

```csharp
matrix.Caption, matrix.Footnote, matrix.Columns, matrix.Rows
matrix.Find("SSO", "Pro")?.GetValue<bool>()          // row label, column label or key
matrix[0, "Price"]?.Text                             // "$475.00", formatted for the current culture
matrix.GetColumnCells("price").Sum(c => c.GetValue<decimal>())
matrix.GetRow("Weight"), matrix.GetColumn("price")
matrix.ToDictionaries()                              // rows as label -> typed value, for JSON or charts
```

Cell values are typed: `string` (text, textarea, dropdown, link), `decimal` (number, currency), `bool` (checkbox) and `DateOnly` (date). `cell.Format(culture, dateFormat)` gives display text.

### Delivery API

```json
{
  "caption": "Oligo pricing",
  "footnote": "Prices exclude shipping.",
  "columns": [
    { "key": "product", "label": "Product", "type": "text", "align": "start", "highlight": false, "currency": null },
    { "key": "price", "label": "Price", "type": "currency", "align": "end", "highlight": false, "currency": "USD" }
  ],
  "rows": [
    { "label": null, "cells": { "product": "Standard Morpholino", "price": 475 } }
  ]
}
```

## Backoffice integration

- **Block labels:** use the `matrix` filter, for example `{umbValue: table | matrix}` or `{=table | matrix:40}`, which shows "2 rows: Alpha, 100 nmol…".
- **Collection views:** add the property as a column and it shows the same summary. This needs Umbraco 17.5 or later.
- **Search:** caption, footnote, headings, row labels and cell text are indexed as plain text (per language), including inside blocks.

## Stored value

```json
{
  "caption": "Oligo pricing",
  "footnote": "Prices exclude shipping.",
  "columns": [{ "key": "e1a2b3c4", "label": "Region" }],
  "rows": [{ "label": "Optional", "cells": { "product": "Alpha", "price": 1234.5, "stock": true } }]
}
```

Empty cells aren't stored, and an all-empty matrix is stored as no value, so **Mandatory** works as expected. `columns` only holds columns that editors added.

## Contributing

The repository includes a sample Umbraco site with demo content, .NET unit tests and browser tests for the backoffice code. See [CONTRIBUTING.md](CONTRIBUTING.md) for how to run them and how releases are published.

Issues and pull requests are welcome at [github.com/ProWorksCorporation/ProWorks.Umbraco.MatrixEditor](https://github.com/ProWorksCorporation/ProWorks.Umbraco.MatrixEditor/issues).

## Licence

[MIT](LICENSE). Built by [ProWorks](https://www.proworks.com). Inspired by the Umbraco 7 MatrixPropEditor by Tim Geyssens; no code from it is reused.
