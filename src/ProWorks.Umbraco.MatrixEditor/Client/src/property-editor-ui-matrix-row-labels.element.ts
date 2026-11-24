import { css, customElement, html, nothing, property, state } from "@umbraco-cms/backoffice/external/lit";
import { UmbLitElement } from "@umbraco-cms/backoffice/lit-element";
import { UmbChangeEvent } from "@umbraco-cms/backoffice/event";
import { UMB_PROPERTY_DATASET_CONTEXT } from "@umbraco-cms/backoffice/property";
import type { UmbPropertyEditorUiElement } from "@umbraco-cms/backoffice/property-editor";
import { resize, toInt, toText } from "./utils.js";
import { matrixInputStyles } from "./styles.js";

/**
 * Data type setting UI for row labels. Shows one input per configured row,
 * and only when "Show row labels" is on.
 * @element proworks-matrix-editor-row-labels
 */
@customElement("proworks-matrix-editor-row-labels")
export class ProWorksMatrixEditorRowLabelsElement extends UmbLitElement implements UmbPropertyEditorUiElement {
  @property({ attribute: false })
  value?: Array<string>;

  @state() private _rows = 2;
  @state() private _showRowLabels = false;
  @state() private _editable = false;

  constructor() {
    super();
    this.consumeContext(UMB_PROPERTY_DATASET_CONTEXT, async (dataset) => {
      if (!dataset) return;
      this.observe(await dataset.propertyValueByAlias<number>("rows"), (v) => (this._rows = toInt(v, 2, 1)), "_rows");
      this.observe(
        await dataset.propertyValueByAlias<boolean>("showRowLabels"),
        (v) => (this._showRowLabels = Boolean(v)),
        "_show",
      );
      this.observe(
        await dataset.propertyValueByAlias<boolean>("editableRowLabels"),
        (v) => (this._editable = Boolean(v)),
        "_editable",
      );
    });
  }

  #onInput(event: Event, index: number) {
    const next = resize(this.value?.map(toText), this._rows, () => "");
    next[index] = (event.target as HTMLInputElement).value;
    this.value = next;
    this.dispatchEvent(new UmbChangeEvent());
  }

  override render() {
    if (!this._showRowLabels) {
      return html`<small>Turn on "Show row labels" to set them.</small>`;
    }
    return html`
      ${this._editable
        ? html`<small>Editors can change these per row. They are used as the starting labels for new rows.</small>`
        : nothing}
      <div class="inputs">
        ${Array.from(
          { length: this._rows },
          (_, i) => html`<input
            aria-label="Row ${i + 1} label"
            placeholder="Row ${i + 1}"
            .value=${toText(this.value?.[i])}
            @input=${(e: Event) => this.#onInput(e, i)}
          />`,
        )}
      </div>
    `;
  }

  static override styles = [
    matrixInputStyles,
    css`
      :host {
        display: block;
      }
      small {
        display: block;
        color: var(--uui-color-text-alt);
        margin-bottom: var(--uui-size-space-2);
      }
      .inputs {
        display: grid;
        gap: var(--uui-size-space-2);
        grid-template-columns: repeat(auto-fill, minmax(10rem, 1fr));
      }
    `,
  ];
}

export default ProWorksMatrixEditorRowLabelsElement;

declare global {
  interface HTMLElementTagNameMap {
    "proworks-matrix-editor-row-labels": ProWorksMatrixEditorRowLabelsElement;
  }
}
