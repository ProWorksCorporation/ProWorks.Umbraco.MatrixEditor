import { UmbUfmFilterBase } from "@umbraco-cms/backoffice/ufm";
import { summarizeMatrix } from "./utils.js";

/**
 * UFM filter for block labels: {umbValue: sizes | matrix} or {=sizes | matrix:40}
 * Renders "3 rows: first, row, values" instead of "[object Object]".
 */
class ProWorksMatrixUfmFilterApi extends UmbUfmFilterBase {
  filter(...args: Array<unknown>): string | undefined | null {
    const [value, maxLength] = args;
    if (value === null || value === undefined) return value as null | undefined;
    if (typeof value !== "object") return String(value);
    return summarizeMatrix(value, parseInt(String(maxLength ?? ""), 10) || 80);
  }
}

export { ProWorksMatrixUfmFilterApi as api };
