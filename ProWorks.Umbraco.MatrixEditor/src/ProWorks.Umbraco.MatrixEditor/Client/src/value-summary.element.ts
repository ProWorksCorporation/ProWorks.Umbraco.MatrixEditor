import { customElement, html, nothing } from "@umbraco-cms/backoffice/external/lit";
import { UmbValueSummaryElementBase } from "@umbraco-cms/backoffice/value-summary";
import type { MatrixValue } from "./types.js";
import { summarizeMatrix } from "./utils.js";

/** Short summary of a matrix value for collection (list view) columns. */
@customElement("proworks-matrix-editor-value-summary")
export class ProWorksMatrixEditorValueSummaryElement extends UmbValueSummaryElementBase<MatrixValue> {
  override render() {
    const text = summarizeMatrix(this._value);
    return text ? html`<span title=${text}>${text}</span>` : nothing;
  }
}

export { ProWorksMatrixEditorValueSummaryElement as element };
