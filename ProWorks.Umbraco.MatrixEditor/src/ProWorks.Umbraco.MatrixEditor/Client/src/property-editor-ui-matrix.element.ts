import {
  css,
  customElement,
  html,
  ifDefined,
  nothing,
  property,
  repeat,
  state,
} from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import { UmbChangeEvent } from "@umbraco-cms/backoffice/event";
import { UmbFormControlMixin, UMB_VALIDATION_EMPTY_LOCALIZATION_KEY } from "@umbraco-cms/backoffice/validation";
import { UmbSorterController } from "@umbraco-cms/backoffice/sorter";
import { UmbId } from "@umbraco-cms/backoffice/id";
import { umbConfirmModal } from "@umbraco-cms/backoffice/modal";
import { UMB_NOTIFICATION_CONTEXT } from "@umbraco-cms/backoffice/notification";
import type {
  UmbPropertyEditorConfigCollection,
  UmbPropertyEditorUiElement,
} from "@umbraco-cms/backoffice/property-editor";
import type {
  MatrixCellValue,
  MatrixColumnConfig,
  MatrixEditorColumn,
  MatrixResolvedColumn,
  MatrixValue,
} from "./types.js";
import {
  cellToInputText,
  coerce,
  isEmptyCell,
  isMultiCellPaste,
  newKey,
  parseClipboardTable,
  toInt,
  toText,
  validateCell,
} from "./utils.js";
import { matrixInputStyles } from "./styles.js";

interface RowModel {
  id: string;
  label: string;
  cells: Record<string, MatrixCellValue>;
}

interface CellIssue {
  row: number;
  key: string;
  message: string;
}

type CellElement = HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement;

/**
 * Matrix property editor: a grid of typed cells with optional headings, row labels, caption and footnote.
 * Supports pasting ranges from spreadsheets and spreadsheet-style keyboard navigation.
 * Originally inspired by the Umbraco 7 "Nibble.MatrixEditor" by Tim Geyssens.
 * @element proworks-matrix-editor
 */
@customElement("proworks-matrix-editor")
export class ProWorksMatrixEditorElement
  extends UmbFormControlMixin<MatrixValue | undefined, typeof UmbLitElement, undefined>(UmbLitElement, undefined)
  implements UmbPropertyEditorUiElement
{
  @property({ type: Boolean, reflect: true })
  readonly = false;

  @property({ type: Boolean })
  mandatory?: boolean;

  @property({ type: String })
  mandatoryMessage = UMB_VALIDATION_EMPTY_LOCALIZATION_KEY;

  @state() private _configColumns: Array<MatrixColumnConfig> = [];
  @state() private _initialRows = 2;
  @state() private _manageRows = false;
  @state() private _minRows = 0;
  @state() private _maxRows = 0;
  @state() private _manageColumns = false;
  @state() private _showRowLabels = false;
  @state() private _editableRowLabels = false;
  @state() private _rowLabels: Array<string> = [];
  @state() private _allowCaption = false;

  @state() private _editorColumns: Array<MatrixEditorColumn> = [];
  @state() private _rows: Array<RowModel> = [];
  @state() private _caption = "";
  @state() private _footnote = "";
  @state() private _showErrors = false;

  /** The value most recently received from, or sent to, the property. */
  #incomingValue: MatrixValue | undefined;
  #notifications?: typeof UMB_NOTIFICATION_CONTEXT.TYPE;

  #sorter = new UmbSorterController<RowModel>(this, {
    getUniqueOfElement: (element) => element.dataset.id,
    getUniqueOfModel: (model) => model.id,
    identifier: "ProWorks.Umbraco.MatrixEditor.Rows",
    itemSelector: ".matrix-row",
    containerSelector: ".matrix-body",
    handleSelector: ".handle",
    onChange: ({ model }) => {
      this._rows = model;
      this.#emit();
    },
  });

  constructor() {
    super();
    this.consumeContext(UMB_NOTIFICATION_CONTEXT, (ctx) => (this.#notifications = ctx));
    this.addValidator(
      "valueMissing",
      () => this.mandatoryMessage || UMB_VALIDATION_EMPTY_LOCALIZATION_KEY,
      () => !!this.mandatory && !this.#hasContent(),
    );
    this.addValidator(
      "customError",
      () => {
        const count = this.#issues().length;
        return count === 1 ? "1 cell needs fixing" : `${count} cells need fixing`;
      },
      () => this.#issues().length > 0,
    );
  }

  public set config(config: UmbPropertyEditorConfigCollection | undefined) {
    if (!config) return;
    const columns = config.getValueByAlias<Array<MatrixColumnConfig>>("columns");
    this._configColumns = Array.isArray(columns) ? columns.filter((c) => c && c.key) : [];
    this._initialRows = toInt(config.getValueByAlias("rows"), 2, 1);
    this._manageRows = Boolean(config.getValueByAlias("manageRows"));
    this._minRows = this._manageRows ? toInt(config.getValueByAlias("minRows"), 0, 0) : 0;
    this._maxRows = this._manageRows ? toInt(config.getValueByAlias("maxRows"), 0, 0) : 0;
    this._manageColumns = Boolean(config.getValueByAlias("manageColumns"));
    this._showRowLabels = Boolean(config.getValueByAlias("showRowLabels"));
    this._editableRowLabels = this._showRowLabels && Boolean(config.getValueByAlias("editableRowLabels"));
    const rowLabels = config.getValueByAlias<Array<string>>("rowLabels");
    this._rowLabels = Array.isArray(rowLabels) ? rowLabels.map(toText) : [];
    this._allowCaption = Boolean(config.getValueByAlias("allowCaption"));
    this.#build(this.#incomingValue);
  }

  @property({ attribute: false })
  public override set value(value: MatrixValue | undefined) {
    // Ignore our own value echoing back, so row ids and focus stay stable while typing.
    if (value === this.#incomingValue && this._rows.length) return;
    this.#incomingValue = value;
    super.value = value;
    this.#build(value);
  }
  public override get value(): MatrixValue | undefined {
    return this.#incomingValue;
  }

  /** Called when the workspace validates (for example on save), so errors show even on untouched matrices. */
  public override checkValidity() {
    this._showErrors = true;
    return super.checkValidity();
  }


  get #columns(): Array<MatrixResolvedColumn> {
    return [
      ...this._configColumns.map((c) => ({ ...c, editorDefined: false })),
      ...this._editorColumns.map((c) => ({ key: c.key, label: c.label, type: "text" as const, editorDefined: true })),
    ];
  }

  #defaultCell(column: MatrixColumnConfig): MatrixCellValue {
    if (!column.defaultValue) return null;
    return coerce(column.type, column.defaultValue, column);
  }

  #newRow(index: number): RowModel {
    const cells: Record<string, MatrixCellValue> = {};
    for (const column of this.#columns) cells[column.key] = this.#defaultCell(column);
    return { id: UmbId.new(), label: this._editableRowLabels ? (this._rowLabels[index] ?? "") : "", cells };
  }

  /** Normalises a stored value against the configuration. Never dispatches change. */
  #build(value: MatrixValue | undefined) {
    const source = value && Array.isArray(value.rows) ? value.rows.filter((r) => r && typeof r === "object") : [];
    this._editorColumns = this._manageColumns && Array.isArray(value?.columns) ? value!.columns.filter((c) => c?.key) : [];
    this._caption = toText(value?.caption);
    this._footnote = toText(value?.footnote);

    const startRows = Math.max(this._initialRows, this._minRows);
    let count = this._manageRows ? Math.max(1, this._minRows, source.length || startRows) : this._initialRows;
    if (!this._manageRows && source.length === 0) count = this._initialRows;

    const rows: Array<RowModel> = [];
    for (let i = 0; i < count; i++) {
      const src = source[i];
      if (!src) {
        const row = this.#newRow(i);
        row.id = this._rows[i]?.id ?? row.id;
        rows.push(row);
        continue;
      }
      const cells: Record<string, MatrixCellValue> = {};
      for (const column of this.#columns) cells[column.key] = src.cells?.[column.key] ?? null;
      rows.push({
        id: this._rows[i]?.id ?? UmbId.new(),
        label: this._editableRowLabels ? toText(src.label ?? this._rowLabels[i]) : "",
        cells,
      });
    }
    this._rows = rows;
    this.#sorter.setModel(this._rows);
  }

  #rowHasContent(row: RowModel) {
    return Object.values(row.cells).some((c) => !isEmptyCell(c));
  }

  #hasContent() {
    return this._rows.some((r) => this.#rowHasContent(r));
  }

  #issues(): Array<CellIssue> {
    const issues: Array<CellIssue> = [];
    const columns = this.#columns;
    this._rows.forEach((row, index) => {
      if (!this.#rowHasContent(row)) return;
      for (const column of columns) {
        const message = validateCell(column, row.cells[column.key]);
        if (message) issues.push({ row: index, key: column.key, message });
      }
    });
    return issues;
  }

  #describeCell(rowIndex: number, key: string) {
    const column = this.#columns.find((c) => c.key === key);
    const columnName = column?.label?.trim() || `Column ${this.#columns.indexOf(column!) + 1}`;
    const rowName = this.#rowLabel(rowIndex) || `Row ${rowIndex + 1}`;
    return `${rowName}, ${columnName}:`;
  }

  /** Scrolls to and focuses the cell behind a validation message. */
  #goToIssue(issue: CellIssue) {
    const column = this.#columns.findIndex((c) => c.key === issue.key);
    const el = this.#cellAt(issue.row, column);
    el?.scrollIntoView({ block: "nearest", inline: "center", behavior: "smooth" });
    this.#focusCell(issue.row, column);
  }

  #toValue(): MatrixValue | undefined {
    if (!this.#hasContent()) return undefined;
    const keys = this.#columns.map((c) => c.key);
    const value: MatrixValue = {
      rows: this._rows.map((row) => {
        const cells: Record<string, MatrixCellValue> = {};
        for (const key of keys) {
          const cell = row.cells[key];
          if (!isEmptyCell(cell)) cells[key] = cell;
        }
        return this._editableRowLabels && row.label.trim() ? { label: row.label, cells } : { cells };
      }),
    };
    if (this._editorColumns.length) value.columns = this._editorColumns.map((c) => ({ key: c.key, label: c.label }));
    if (this._allowCaption && this._caption.trim()) value.caption = this._caption;
    if (this._allowCaption && this._footnote.trim()) value.footnote = this._footnote;
    return value;
  }

  #emit() {
    const value = this.#toValue();
    this.#incomingValue = value;
    super.value = value;
    this.#sorter.setModel(this._rows);
    this.pristine = false;
    this._showErrors = true;
    this.dispatchEvent(new UmbChangeEvent());
  }

  #setCell(rowIndex: number, key: string, cell: MatrixCellValue) {
    this._rows = this._rows.map((row, r) => (r === rowIndex ? { ...row, cells: { ...row.cells, [key]: cell } } : row));
    this.#emit();
  }


  get #canAddRow() {
    return this._manageRows && !this.readonly && (this._maxRows === 0 || this._rows.length < this._maxRows);
  }

  get #canRemoveRow() {
    return this._manageRows && !this.readonly && this._rows.length > Math.max(1, this._minRows);
  }

  async #insertRow(index: number, from?: RowModel, focusColumn = 0) {
    if (!this.#canAddRow) return;
    const row = from
      ? { id: UmbId.new(), label: from.label, cells: { ...from.cells } }
      : this.#newRow(index);
    this._rows = [...this._rows.slice(0, index), row, ...this._rows.slice(index)];
    this.#emit();
    await this.updateComplete;
    this.#focusCell(index, focusColumn);
  }

  async #removeRow(index: number) {
    if (!this.#canRemoveRow) return;
    const row = this._rows[index];
    if (this.#rowHasContent(row)) {
      try {
        await umbConfirmModal(this, {
          headline: "Remove row",
          content: "Are you sure you want to remove this row?",
          color: "danger",
          confirmLabel: "Remove",
        });
      } catch {
        return;
      }
    }
    this._rows = this._rows.filter((r) => r.id !== row.id);
    this.#emit();
  }

  async #addEditorColumn() {
    const column: MatrixEditorColumn = { key: newKey("e"), label: "" };
    this._editorColumns = [...this._editorColumns, column];
    this._rows = this._rows.map((r) => ({ ...r, cells: { ...r.cells, [column.key]: null } }));
    this.#emit();
    await this.updateComplete;
    this.shadowRoot?.querySelector<HTMLInputElement>(`input[data-column-label="${column.key}"]`)?.focus();
  }

  async #removeEditorColumn(key: string) {
    const hasContent = this._rows.some((r) => !isEmptyCell(r.cells[key]));
    if (hasContent) {
      try {
        await umbConfirmModal(this, {
          headline: "Remove column",
          content: "This column has content. Are you sure you want to remove it?",
          color: "danger",
          confirmLabel: "Remove",
        });
      } catch {
        return;
      }
    }
    this._editorColumns = this._editorColumns.filter((c) => c.key !== key);
    this._rows = this._rows.map((r) => {
      const cells = { ...r.cells };
      delete cells[key];
      return { ...r, cells };
    });
    this.#emit();
  }

  #renameEditorColumn(key: string, label: string) {
    this._editorColumns = this._editorColumns.map((c) => (c.key === key ? { ...c, label } : c));
    this.#emit();
  }

  #rowLabel(index: number) {
    if (!this._showRowLabels) return "";
    return this._editableRowLabels ? (this._rows[index]?.label ?? "") : (this._rowLabels[index] ?? "");
  }


  #cellAt(row: number, column: number) {
    return this.shadowRoot?.querySelector<CellElement>(`[data-r="${row}"][data-c="${column}"]`) ?? null;
  }

  #focusCell(row: number, column: number) {
    const el = this.#cellAt(row, column);
    if (!el) return false;
    el.focus();
    if (el instanceof HTMLInputElement && el.type !== "checkbox" && el.type !== "date") el.select();
    return true;
  }

  #onKeyDown(event: KeyboardEvent) {
    const el = event.target as CellElement;
    if (!el?.dataset?.r) return;
    const r = Number(el.dataset.r);
    const c = Number(el.dataset.c);
    const mod = event.ctrlKey || event.metaKey;

    if (event.key === "Enter" && mod) {
      event.preventDefault();
      this.#insertRow(r + 1, undefined, c);
      return;
    }

    const isText = el instanceof HTMLInputElement && !["checkbox", "date"].includes(el.type);
    const isTextarea = el instanceof HTMLTextAreaElement;
    const isSelect = el instanceof HTMLSelectElement;
    const caret = isText || isTextarea ? (el as HTMLInputElement).selectionStart ?? 0 : 0;
    const caretEnd = isText || isTextarea ? (el as HTMLInputElement).selectionEnd ?? 0 : 0;
    const length = isText || isTextarea ? el.value.length : 0;
    const atStart = caret === 0 && caretEnd === 0;
    const atEnd = caret === length && caretEnd === length;

    let target: [number, number] | null = null;
    switch (event.key) {
      case "ArrowUp":
        if (mod || isText || el.type === "checkbox" || (isTextarea && atStart)) target = [r - 1, c];
        break;
      case "ArrowDown":
        if (mod || isText || el.type === "checkbox" || (isTextarea && atEnd)) target = [r + 1, c];
        break;
      case "ArrowLeft":
        if (mod || isSelect || el.type === "checkbox" || ((isText || isTextarea) && atStart)) target = [r, c - 1];
        break;
      case "ArrowRight":
        if (mod || isSelect || el.type === "checkbox" || ((isText || isTextarea) && atEnd)) target = [r, c + 1];
        break;
      case "Enter":
        if (isText || isSelect) target = [event.shiftKey ? r - 1 : r + 1, c];
        break;
    }
    if (target && this.#focusCell(target[0], target[1])) event.preventDefault();
  }

  async #onPaste(event: ClipboardEvent) {
    const el = event.target as CellElement;
    if (!el?.dataset?.r || this.readonly) return;
    const text = event.clipboardData?.getData("text/plain") ?? "";
    if (!isMultiCellPaste(text)) return;
    event.preventDefault();

    const startRow = Number(el.dataset.r);
    const startCol = Number(el.dataset.c);
    const columns = this.#columns;
    let grid = parseClipboardTable(text);

    // Skip a header row if its cells match the column labels (cells beyond the matrix are ignored).
    const header = grid[0];
    const compared = header
      .map((h, j) => ({ h: h.trim().toLowerCase(), label: columns[startCol + j]?.label?.trim().toLowerCase() }))
      .filter((x) => x.label !== undefined && x.h !== "");
    if (grid.length > 1 && compared.length > 0 && compared.every((x) => x.h === x.label)) {
      grid = grid.slice(1);
    }

    const rows = [...this._rows];
    let skippedRows = 0;
    let skippedCells = 0;
    grid.forEach((values, i) => {
      const rowIndex = startRow + i;
      if (rowIndex >= rows.length) {
        if (this._manageRows && (this._maxRows === 0 || rows.length < this._maxRows)) {
          rows.push(this.#newRow(rowIndex));
        } else {
          skippedRows++;
          return;
        }
      }
      const cells = { ...rows[rowIndex].cells };
      values.forEach((raw, j) => {
        const column = columns[startCol + j];
        if (!column) {
          if (raw.trim()) skippedCells++;
          return;
        }
        cells[column.key] = coerce(column.type, raw, column);
      });
      rows[rowIndex] = { ...rows[rowIndex], cells };
    });

    this._rows = rows;
    this.#emit();

    if (skippedRows || skippedCells) {
      const parts = [];
      if (skippedRows) parts.push(`${skippedRows} ${skippedRows === 1 ? "row" : "rows"}`);
      if (skippedCells) parts.push(`${skippedCells} ${skippedCells === 1 ? "cell" : "cells"}`);
      this.#notifications?.peek("warning", {
        data: {
          headline: "Some pasted content didn't fit",
          message: `${parts.join(" and ")} beyond the matrix ${skippedRows + skippedCells === 1 ? "was" : "were"} left out.`,
        },
      });
    }
  }


  #align(column: MatrixColumnConfig) {
    if (column.align) return column.align;
    if (column.type === "number" || column.type === "currency") return "end";
    if (column.type === "checkbox") return "center";
    return "start";
  }

  #currencySymbol(code?: string) {
    if (!code) return "";
    try {
      return (
        new Intl.NumberFormat(undefined, { style: "currency", currency: code })
          .formatToParts(0)
          .find((p) => p.type === "currency")?.value ?? code
      );
    } catch {
      return code;
    }
  }

  #track(column: MatrixColumnConfig) {
    switch (column.type) {
      case "checkbox":
        return "minmax(4rem, max-content)";
      case "textarea":
        return "minmax(12rem, 2fr)";
      case "number":
      case "currency":
      case "date":
        return "minmax(8rem, 1fr)";
      default:
        return "minmax(9rem, 1.5fr)";
    }
  }

  override render() {
    const columns = this.#columns;
    const showActions = this._manageRows && !this.readonly;
    const showHeader = this._manageColumns || columns.some((c) => c.label?.trim());
    const template = [
      this._showRowLabels ? (this._editableRowLabels ? "minmax(8rem, 1fr)" : "minmax(4rem, max-content)") : "",
      ...columns.map((c) => this.#track(c)),
      showActions || (this._manageColumns && !this.readonly) ? "auto" : "",
    ].join(" ");

    if (!columns.length) {
      return html`<p class="empty">This matrix has no columns yet. Add some in the data type settings.</p>`;
    }

    const issues = this._showErrors ? this.#issues() : [];
    const issueKeys = new Set(issues.map((i) => `${i.row}:${i.key}`));

    return html`
      ${this._allowCaption
        ? html`<input
            class="caption"
            aria-label="Caption"
            placeholder="Caption (optional)"
            .value=${this._caption}
            ?readonly=${this.readonly}
            @input=${(e: Event) => {
              this._caption = (e.target as HTMLInputElement).value;
              this.#emit();
            }}
          />`
        : nothing}
      <div class="matrix-scroll">
        <div class="matrix" role="grid" aria-readonly=${this.readonly ? "true" : "false"} style="grid-template-columns: ${template}">
          ${showHeader ? this.#renderHeader(columns, showActions) : nothing}
          <div
            class="matrix-body"
            role="rowgroup"
            @keydown=${this.#onKeyDown}
            @paste=${this.#onPaste}
          >
            ${repeat(
              this._rows,
              (row) => row.id,
              (row, rowIndex) => this.#renderRow(row, rowIndex, columns, showActions, issueKeys),
            )}
          </div>
        </div>
      </div>
      ${issues.length
        ? html`<ul class="issues" role="alert">
            ${issues.slice(0, 5).map(
              (i) => html`<li>
                <button type="button" class="issue" @click=${() => this.#goToIssue(i)}>
                  ${this.#describeCell(i.row, i.key)} ${i.message}
                </button>
              </li>`,
            )}
            ${issues.length > 5 ? html`<li>…and ${issues.length - 5} more</li>` : nothing}
          </ul>`
        : nothing}
      ${this._allowCaption
        ? html`<textarea
            class="footnote"
            aria-label="Footnote"
            placeholder="Footnote (optional), for example: Prices per person"
            rows="2"
            .value=${this._footnote}
            ?readonly=${this.readonly}
            @input=${(e: Event) => {
              this._footnote = (e.target as HTMLTextAreaElement).value;
              this.#emit();
            }}
          ></textarea>`
        : nothing}
      ${this.readonly ? nothing : this.#renderToolbar()}
    `;
  }

  #renderToolbar() {
    const canAddColumn = this._manageColumns;
    if (!this.#canAddRow && !canAddColumn) {
      return html`<p class="hint">Tip: paste a range from Excel or Google Sheets into any cell.</p>`;
    }
    return html`
      <div class="toolbar">
        ${this.#canAddRow
          ? html`<uui-button look="placeholder" label="Add row" @click=${() => this.#insertRow(this._rows.length)}></uui-button>`
          : nothing}
        ${canAddColumn
          ? html`<uui-button look="placeholder" label="Add column" @click=${this.#addEditorColumn}></uui-button>`
          : nothing}
      </div>
      <p class="hint">
        Tip: paste a range from Excel or Google Sheets into any cell. Use the arrow keys to move between cells${this
          ._manageRows
          ? html`, and <kbd>Ctrl</kbd>/<kbd>⌘</kbd> + <kbd>Enter</kbd> to add a row below`
          : nothing}.
      </p>
    `;
  }

  #renderHeader(columns: Array<MatrixResolvedColumn>, showActions: boolean) {
    return html`
      <div class="matrix-row matrix-head" role="row">
        ${this._showRowLabels ? html`<div role="columnheader"></div>` : nothing}
        ${columns.map(
          (column, index) => html`
            <div
              role="columnheader"
              class="head-cell align-${this.#align(column)} ${column.highlight ? "highlight" : ""}"
            >
              ${column.editorDefined
                ? html`<span class="editor-column">
                    <input
                      data-column-label=${column.key}
                      aria-label="Column ${index + 1} heading"
                      placeholder="Column ${index + 1}"
                      .value=${column.label}
                      ?readonly=${this.readonly}
                      @input=${(e: Event) => this.#renameEditorColumn(column.key, (e.target as HTMLInputElement).value)}
                    />
                    ${this.readonly
                      ? nothing
                      : html`<uui-button
                          compact
                          color="danger"
                          label="Remove column"
                          title="Remove column"
                          @click=${() => this.#removeEditorColumn(column.key)}
                          ><uui-icon name="icon-trash"></uui-icon
                        ></uui-button>`}
                  </span>`
                : html`<span>${column.label}</span>${column.required
                      ? html`<span class="required" aria-hidden="true">*</span>`
                      : nothing}`}
            </div>
          `,
        )}
        ${showActions || (this._manageColumns && !this.readonly) ? html`<div class="actions-head"></div>` : nothing}
      </div>
    `;
  }

  #renderRow(
    row: RowModel,
    rowIndex: number,
    columns: Array<MatrixResolvedColumn>,
    showActions: boolean,
    issueKeys: Set<string>,
  ) {
    const rowLabel = this.#rowLabel(rowIndex);
    return html`
      <div class="matrix-row" role="row" data-id=${row.id}>
        ${this._showRowLabels
          ? html`<div class="row-label" role="rowheader">
              ${this._editableRowLabels
                ? html`<input
                    aria-label="Row ${rowIndex + 1} label"
                    placeholder="Row ${rowIndex + 1}"
                    .value=${row.label}
                    ?readonly=${this.readonly}
                    @input=${(e: Event) => {
                      this._rows = this._rows.map((r) =>
                        r.id === row.id ? { ...r, label: (e.target as HTMLInputElement).value } : r,
                      );
                      this.#emit();
                    }}
                  />`
                : rowLabel}
            </div>`
          : nothing}
        ${columns.map((column, c) => {
          const invalid = issueKeys.has(`${rowIndex}:${column.key}`);
          return html`<div role="gridcell" class="cell align-${this.#align(column)} ${column.highlight ? "highlight" : ""}">
            ${this.#renderInput(column, row.cells[column.key], rowIndex, c, rowLabel, invalid)}
          </div>`;
        })}
        ${showActions
          ? html`<div class="row-actions">
              ${this._rows.length > 1
                ? html`<uui-icon class="handle" name="icon-navigation" title="Drag to reorder"></uui-icon>`
                : nothing}
              <uui-button
                compact
                label="Duplicate row"
                title="Duplicate row"
                ?disabled=${!this.#canAddRow}
                @click=${() => this.#insertRow(rowIndex + 1, row)}
              ><uui-icon name="icon-documents"></uui-icon></uui-button>
              <uui-button
                compact
                label="Insert row below"
                title="Insert row below"
                ?disabled=${!this.#canAddRow}
                @click=${() => this.#insertRow(rowIndex + 1)}
              ><uui-icon name="icon-add"></uui-icon></uui-button>
              <uui-button
                compact
                color="danger"
                label="Remove row"
                title="Remove row"
                ?disabled=${!this.#canRemoveRow}
                @click=${() => this.#removeRow(rowIndex)}
              ><uui-icon name="icon-trash"></uui-icon></uui-button>
            </div>`
          : this._manageColumns && !this.readonly
            ? html`<div></div>`
            : nothing}
      </div>
    `;
  }

  #renderInput(
    column: MatrixResolvedColumn,
    value: MatrixCellValue | undefined,
    r: number,
    c: number,
    rowLabel: string,
    invalid: boolean,
  ) {
    const label = `${rowLabel || `Row ${r + 1}`}, ${column.label?.trim() || `Column ${c + 1}`}`;
    const text = cellToInputText(value);
    const style = `text-align: ${this.#align(column)}`;
    const onText = (e: Event) => this.#setCell(r, column.key, coerce(column.type, (e.target as HTMLInputElement).value, column));

    switch (column.type) {
      case "checkbox":
        return html`<input
          type="checkbox"
          data-r=${r}
          data-c=${c}
          aria-label=${label}
          .checked=${value === true}
          ?disabled=${this.readonly}
          @change=${(e: Event) => this.#setCell(r, column.key, (e.target as HTMLInputElement).checked)}
        />`;
      case "textarea":
        return html`<textarea
          data-r=${r}
          data-c=${c}
          aria-label=${label}
          aria-invalid=${invalid ? "true" : "false"}
          placeholder=${ifDefined(column.placeholder)}
          rows="2"
          style=${style}
          .value=${text}
          ?readonly=${this.readonly}
          @input=${onText}
        ></textarea>`;
      case "dropdown": {
        const options = column.options ?? [];
        const unknown = text && !options.includes(text);
        return html`<select
          data-r=${r}
          data-c=${c}
          aria-label=${label}
          aria-invalid=${invalid ? "true" : "false"}
          ?disabled=${this.readonly}
          @change=${(e: Event) => this.#setCell(r, column.key, (e.target as HTMLSelectElement).value || null)}
        >
          <option value="" ?selected=${!text}>${column.placeholder || "Select…"}</option>
          ${options.map((o) => html`<option value=${o} ?selected=${o === text}>${o}</option>`)}
          ${unknown ? html`<option value=${text} selected>${text} (not an option)</option>` : nothing}
        </select>`;
      }
      case "date": {
        // Show invalid (for example pasted) text as text, so the editor can see and fix it.
        const isIso = !text || /^\d{4}-\d{2}-\d{2}$/.test(text);
        return html`<input
          type=${isIso ? "date" : "text"}
          data-r=${r}
          data-c=${c}
          aria-label=${label}
          aria-invalid=${invalid ? "true" : "false"}
          style=${style}
          .value=${text}
          ?readonly=${this.readonly}
          @change=${onText}
          @input=${isIso ? nothing : onText}
        />`;
      }
      case "currency":
        return html`<span class="affixed">
          <span class="affix" aria-hidden="true">${this.#currencySymbol(column.currency)}</span>
          <input
            inputmode="decimal"
            data-r=${r}
            data-c=${c}
            aria-label="${label}${column.currency ? ` (${column.currency})` : ""}"
            aria-invalid=${invalid ? "true" : "false"}
            placeholder=${ifDefined(column.placeholder)}
            style=${style}
            .value=${text}
            ?readonly=${this.readonly}
            @change=${onText}
            @input=${onText}
          />
        </span>`;
      default:
        return html`<input
          type=${column.type === "link" ? "url" : "text"}
          inputmode=${column.type === "number" ? "decimal" : column.type === "link" ? "url" : "text"}
          data-r=${r}
          data-c=${c}
          aria-label=${label}
          aria-invalid=${invalid ? "true" : "false"}
          placeholder=${ifDefined(column.placeholder)}
          style=${style}
          .value=${text}
          ?readonly=${this.readonly}
          @input=${onText}
        />`;
    }
  }

  static override styles = [
    matrixInputStyles,
    css`
      :host {
        display: block;
      }
      .matrix-scroll {
        overflow-x: auto;
        padding: 2px;
      }
      .matrix {
        display: grid;
        gap: var(--uui-size-space-2);
        min-width: min-content;
      }
      .matrix-body {
        display: grid;
        grid-column: 1 / -1;
        grid-template-columns: subgrid;
        row-gap: var(--uui-size-space-2);
      }
      .matrix-row {
        display: grid;
        grid-column: 1 / -1;
        grid-template-columns: subgrid;
        align-items: center;
      }
      .matrix-row[drag-placeholder] {
        opacity: 0.4;
      }
      .matrix-head {
        font-weight: 700;
        align-items: end;
      }
      .head-cell {
        padding: 0 var(--uui-size-space-1);
      }
      .required {
        color: var(--uui-color-danger);
        margin-left: 2px;
      }
      .editor-column {
        display: flex;
        gap: var(--uui-size-space-1);
        align-items: center;
        font-weight: 400;
      }
      .align-center {
        text-align: center;
      }
      .align-end {
        text-align: end;
      }
      .cell.align-center {
        display: flex;
        justify-content: center;
      }
      .highlight {
        background: var(--uui-color-surface-alt);
        box-shadow: 0 0 0 var(--uui-size-space-1) var(--uui-color-surface-alt);
        border-radius: 1px;
      }
      .row-label {
        font-weight: 700;
        padding-right: var(--uui-size-space-2);
      }
      [aria-invalid="true"] {
        border-color: var(--uui-color-danger) !important;
      }
      textarea {
        field-sizing: content;
      }
      .affixed {
        display: flex;
        align-items: stretch;
      }
      .affix {
        display: flex;
        align-items: center;
        padding: 0 var(--uui-size-space-2);
        border: 1px solid var(--uui-color-border);
        border-right: 0;
        border-radius: var(--uui-border-radius) 0 0 var(--uui-border-radius);
        background: var(--uui-color-surface-alt);
        color: var(--uui-color-text-alt);
      }
      .affix:empty {
        display: none;
      }
      .affixed .affix:not(:empty) + input {
        border-top-left-radius: 0;
        border-bottom-left-radius: 0;
      }
      /* Keep row actions visible when a wide matrix scrolls sideways. */
      .row-actions,
      .actions-head {
        position: sticky;
        right: 0;
        z-index: 1;
        background: var(--uui-color-surface);
        padding-left: var(--uui-size-space-1);
        align-self: stretch;
      }
      .row-actions {
        display: flex;
        align-items: center;
        gap: var(--uui-size-space-1);
      }
      .handle {
        cursor: grab;
        padding: 0 var(--uui-size-space-2);
      }
      .toolbar {
        display: flex;
        gap: var(--uui-size-space-3);
        margin-top: var(--uui-size-space-3);
      }
      .toolbar uui-button {
        flex: 1;
      }
      .caption {
        margin-bottom: var(--uui-size-space-3);
        font-weight: 700;
      }
      .footnote {
        margin-top: var(--uui-size-space-3);
        font-size: var(--uui-type-small-size);
      }
      .issue {
        all: unset;
        cursor: pointer;
        text-decoration: underline;
        text-underline-offset: 2px;
      }
      .issue:focus-visible {
        outline: 2px solid var(--uui-color-focus);
      }
      .issues {
        margin: var(--uui-size-space-3) 0 0;
        padding-left: var(--uui-size-space-5);
        color: var(--uui-color-danger);
      }
      .hint {
        margin: var(--uui-size-space-2) 0 0;
        color: var(--uui-color-text-alt);
        font-size: var(--uui-type-small-size);
      }
      kbd {
        font: inherit;
        padding: 0 3px;
        border: 1px solid var(--uui-color-border);
        border-radius: 3px;
      }
      .empty {
        color: var(--uui-color-text-alt);
      }
    `,
  ];
}

export default ProWorksMatrixEditorElement;

declare global {
  interface HTMLElementTagNameMap {
    "proworks-matrix-editor": ProWorksMatrixEditorElement;
  }
}
