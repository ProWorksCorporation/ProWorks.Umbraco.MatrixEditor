import { css, customElement, html, nothing, property, repeat, state } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import { UmbChangeEvent } from "@umbraco-cms/backoffice/event";
import { UmbSorterController } from "@umbraco-cms/backoffice/sorter";
import type { UmbPropertyEditorUiElement } from "@umbraco-cms/backoffice/property-editor";
import { MATRIX_COLUMN_TYPES, type MatrixAlignment, type MatrixColumnConfig, type MatrixColumnType } from "./types.js";
import { newKey } from "./utils.js";
import { matrixInputStyles } from "./styles.js";

/**
 * Data type setting UI for defining the Matrix columns: label, type and per-column options.
 * @element proworks-matrix-editor-columns
 */
@customElement("proworks-matrix-editor-columns")
export class ProWorksMatrixEditorColumnsElement extends UmbLitElement implements UmbPropertyEditorUiElement {
  @state() private _columns: Array<MatrixColumnConfig> = [];
  @state() private _expanded = new Set<string>();

  @property({ attribute: false })
  public set value(value: Array<MatrixColumnConfig> | undefined) {
    this._columns = Array.isArray(value) ? value.filter((c) => c && c.key) : [];
    this.#sorter.setModel(this._columns);
  }
  public get value(): Array<MatrixColumnConfig> {
    return this._columns;
  }

  #sorter = new UmbSorterController<MatrixColumnConfig>(this, {
    getUniqueOfElement: (element) => element.dataset.key,
    getUniqueOfModel: (model) => model.key,
    identifier: "ProWorks.Umbraco.MatrixEditor.Columns",
    itemSelector: ".column",
    containerSelector: ".columns",
    handleSelector: ".handle",
    onChange: ({ model }) => {
      this._columns = model;
      this.#emit();
    },
  });

  #emit() {
    this.#sorter.setModel(this._columns);
    this.dispatchEvent(new UmbChangeEvent());
  }

  #update(key: string, patch: Partial<MatrixColumnConfig>) {
    this._columns = this._columns.map((c) => {
      if (c.key !== key) return c;
      const next: MatrixColumnConfig = { ...c, ...patch };
      // Drop settings that no longer apply, so stored config stays tidy.
      if (next.type !== "dropdown") delete next.options;
      if (next.type !== "currency") delete next.currency;
      for (const k of ["placeholder", "defaultValue", "currency"] as const) if (next[k] === "") delete next[k];
      if (!next.required) delete next.required;
      if (!next.highlight) delete next.highlight;
      if (!next.align || (next.align as string) === "auto") delete next.align;
      return next;
    });
    this.#emit();
  }

  async #add() {
    const column: MatrixColumnConfig = { key: newKey(), label: "", type: "text" };
    this._columns = [...this._columns, column];
    this._expanded = new Set(this._expanded).add(column.key);
    this.#emit();
    await this.updateComplete;
    this.shadowRoot?.querySelector<HTMLInputElement>(`.column[data-key="${column.key}"] input.label`)?.focus();
  }

  #remove(key: string) {
    this._columns = this._columns.filter((c) => c.key !== key);
    this.#emit();
  }

  #toggle(key: string) {
    const next = new Set(this._expanded);
    if (next.has(key)) next.delete(key);
    else next.add(key);
    this._expanded = next;
  }

  override render() {
    return html`
      <div class="columns">
        ${repeat(
          this._columns,
          (c) => c.key,
          (c, i) => this.#renderColumn(c, i),
        )}
      </div>
      <uui-button class="add" look="placeholder" label="Add column" @click=${this.#add}></uui-button>
    `;
  }

  #renderColumn(column: MatrixColumnConfig, index: number) {
    const expanded = this._expanded.has(column.key);
    const id = (name: string) => `${column.key}-${name}`;
    return html`
      <div class="column" data-key=${column.key}>
        <div class="summary">
          <uui-icon class="handle" name="icon-navigation" title="Drag to reorder"></uui-icon>
          <input
            class="label"
            aria-label="Column ${index + 1} label"
            placeholder="Column ${index + 1} label"
            .value=${column.label ?? ""}
            @input=${(e: Event) => this.#update(column.key, { label: (e.target as HTMLInputElement).value })}
          />
          <select
            aria-label="Column ${index + 1} type"
            .value=${column.type}
            @change=${(e: Event) =>
              this.#update(column.key, { type: (e.target as HTMLSelectElement).value as MatrixColumnType })}
          >
            ${MATRIX_COLUMN_TYPES.map(
              (t) => html`<option value=${t.value} ?selected=${t.value === column.type}>${t.name}</option>`,
            )}
          </select>
          <uui-button
            compact
            label=${expanded ? "Hide column options" : "Show column options"}
            title=${expanded ? "Hide options" : "Options"}
            aria-expanded=${expanded ? "true" : "false"}
            @click=${() => this.#toggle(column.key)}
          ><uui-icon name=${expanded ? "icon-arrow-up" : "icon-settings"}></uui-icon></uui-button>
          <uui-button compact color="danger" label="Remove column" title="Remove column" @click=${() => this.#remove(column.key)}>
            <uui-icon name="icon-trash"></uui-icon>
          </uui-button>
        </div>
        ${expanded
          ? html`<div class="details">
              <label class="check">
                <input
                  type="checkbox"
                  .checked=${!!column.required}
                  @change=${(e: Event) => this.#update(column.key, { required: (e.target as HTMLInputElement).checked })}
                />
                Required on every row that has content
              </label>
              <label class="check">
                <input
                  type="checkbox"
                  .checked=${!!column.highlight}
                  @change=${(e: Event) => this.#update(column.key, { highlight: (e.target as HTMLInputElement).checked })}
                />
                Highlight this column (for example, a recommended plan)
              </label>
              <div class="fields">
                <label for=${id("align")}>Alignment</label>
                <select
                  id=${id("align")}
                  .value=${column.align ?? "auto"}
                  @change=${(e: Event) =>
                    this.#update(column.key, { align: (e.target as HTMLSelectElement).value as MatrixAlignment })}
                >
                  <option value="auto" ?selected=${!column.align}>
                    Automatic (numbers at the end, checkboxes centered)
                  </option>
                  <option value="start" ?selected=${column.align === "start"}>Start</option>
                  <option value="center" ?selected=${column.align === "center"}>Center</option>
                  <option value="end" ?selected=${column.align === "end"}>End</option>
                </select>
                ${column.type === "checkbox"
                  ? nothing
                  : html`<label for=${id("placeholder")}>Placeholder</label>
                      <input
                        id=${id("placeholder")}
                        .value=${column.placeholder ?? ""}
                        @input=${(e: Event) => this.#update(column.key, { placeholder: (e.target as HTMLInputElement).value })}
                      />`}
                <label for=${id("default")}>Default for new rows</label>
                <input
                  id=${id("default")}
                  placeholder=${column.type === "checkbox" ? "true or false" : column.type === "date" ? "YYYY-MM-DD" : ""}
                  .value=${column.defaultValue ?? ""}
                  @input=${(e: Event) => this.#update(column.key, { defaultValue: (e.target as HTMLInputElement).value })}
                />
                ${column.type === "currency"
                  ? html`<label for=${id("currency")}>Currency code</label>
                      <input
                        id=${id("currency")}
                        placeholder="USD"
                        maxlength="3"
                        .value=${column.currency ?? ""}
                        @input=${(e: Event) =>
                          this.#update(column.key, { currency: (e.target as HTMLInputElement).value.toUpperCase() })}
                      />`
                  : nothing}
                ${column.type === "dropdown"
                  ? html`<label for=${id("options")}>Options (one per line)</label>
                      <textarea
                        id=${id("options")}
                        rows="4"
                        .value=${(column.options ?? []).join("\n")}
                        @input=${(e: Event) =>
                          this.#update(column.key, {
                            options: (e.target as HTMLTextAreaElement).value
                              .split("\n")
                              .map((o) => o.trim())
                              .filter((o) => o !== ""),
                          })}
                      ></textarea>`
                  : nothing}
                <span class="key-label">Key</span>
                <code class="key" title="Use this key, or the label, to read this column in code">${column.key}</code>
              </div>
            </div>`
          : nothing}
      </div>
    `;
  }

  static override styles = [
    matrixInputStyles,
    css`
      :host {
        display: block;
      }
      .columns {
        display: grid;
        gap: var(--uui-size-space-3);
      }
      .column {
        border: 1px solid var(--uui-color-border);
        border-radius: var(--uui-border-radius);
        background: var(--uui-color-surface);
        padding: var(--uui-size-space-3);
      }
      .column[drag-placeholder] {
        opacity: 0.4;
      }
      .summary {
        display: grid;
        grid-template-columns: auto 1fr minmax(9rem, 14rem) auto auto;
        gap: var(--uui-size-space-2);
        align-items: center;
      }
      .handle {
        cursor: grab;
      }
      .details {
        margin-top: var(--uui-size-space-4);
        display: grid;
        gap: var(--uui-size-space-3);
      }
      .check {
        display: flex;
        gap: var(--uui-size-space-2);
        align-items: center;
      }
      .fields {
        display: grid;
        grid-template-columns: max-content 1fr;
        gap: var(--uui-size-space-2) var(--uui-size-space-4);
        align-items: center;
      }
      .key {
        color: var(--uui-color-text-alt);
        font-size: var(--uui-type-small-size);
      }
      .add {
        display: block;
        margin-top: var(--uui-size-space-3);
      }
    `,
  ];
}

export default ProWorksMatrixEditorColumnsElement;

declare global {
  interface HTMLElementTagNameMap {
    "proworks-matrix-editor-columns": ProWorksMatrixEditorColumnsElement;
  }
}
