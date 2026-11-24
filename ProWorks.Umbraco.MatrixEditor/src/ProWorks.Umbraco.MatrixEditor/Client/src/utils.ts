import type { MatrixCellValue, MatrixColumnConfig, MatrixColumnType, MatrixValue } from "./types.js";

/** Returns a copy of `source` with exactly `length` entries, trimming extras or padding with `fill()`. */
export function resize<T>(source: ReadonlyArray<T> | undefined | null, length: number, fill: () => T): Array<T> {
  const result = Array.isArray(source) ? source.slice(0, length) : [];
  while (result.length < length) result.push(fill());
  return result;
}

/** Coerces a config value (number, numeric string, undefined) into an integer with a floor. */
export function toInt(value: unknown, fallback: number, min = 0): number {
  const parsed = parseInt(String(value ?? ""), 10);
  return Number.isNaN(parsed) ? fallback : Math.max(min, parsed);
}

export function toText(value: unknown): string {
  return value === null || value === undefined ? "" : String(value);
}

/** Short random key for columns. */
export function newKey(prefix = "c"): string {
  return prefix + Math.random().toString(36).slice(2, 10);
}

export function isEmptyCell(value: MatrixCellValue | undefined): boolean {
  return value === null || value === undefined || value === false || (typeof value === "string" && value.trim() === "");
}

const TRUTHY = /^(true|yes|y|1|x|✓|✔|on)$/i;
const ISO_DATE = /^\d{4}-\d{2}-\d{2}$/;
const LINK = /^(https?:\/\/[^\s]+|mailto:[^\s]+|tel:[^\s]+|\/[^\s]*|#[^\s]*)$/i;

/**
 * Converts raw text (typed or pasted) into the stored value for a column type.
 * Unparseable input is kept as the raw string so validation can flag it rather than silently dropping it.
 */
export function coerce(type: MatrixColumnType, raw: string, column?: Pick<MatrixColumnConfig, "options">): MatrixCellValue {
  const text = raw.trim();
  switch (type) {
    case "number":
    case "currency": {
      if (text === "") return null;
      // Strip currency symbols, spaces and thousands separators: "$1,234.50" -> 1234.5
      const cleaned = text.replace(/[^\d.\-eE]/g, "");
      const n = cleaned === "" ? NaN : Number(cleaned);
      return Number.isFinite(n) ? n : raw;
    }
    case "checkbox":
      return TRUTHY.test(text);
    case "date": {
      if (text === "") return null;
      if (ISO_DATE.test(text)) return text;
      const parsed = new Date(text);
      if (!Number.isNaN(parsed.getTime())) {
        const local = new Date(parsed.getTime() - parsed.getTimezoneOffset() * 60000);
        return local.toISOString().slice(0, 10);
      }
      return raw;
    }
    case "dropdown": {
      if (text === "") return null;
      const wanted = normalizeOption(text);
      const match = column?.options?.find((o) => normalizeOption(o) === wanted);
      return match ?? raw;
    }
    default:
      return raw;
  }
}

/**
 * Loose comparison key for dropdown options: ignores case, whitespace and Unicode look-alikes
 * (for example "300 NMOL" matches "300nmol", and the micro sign µ matches the Greek letter μ).
 */
export function normalizeOption(value: string): string {
  return value.normalize("NFKC").replace(/\s+/g, "").toLowerCase();
}

/** Returns an error message for an invalid cell, or null. Empty cells are only invalid when required. */
export function validateCell(column: MatrixColumnConfig, value: MatrixCellValue | undefined): string | null {
  if (isEmptyCell(value)) {
    return column.required && column.type !== "checkbox" ? "is required" : null;
  }
  switch (column.type) {
    case "number":
    case "currency":
      return typeof value === "number" && Number.isFinite(value) ? null : "must be a number";
    case "date":
      return typeof value === "string" && ISO_DATE.test(value) && !Number.isNaN(Date.parse(value))
        ? null
        : "must be a valid date";
    case "dropdown":
      return column.options?.includes(String(value)) ? null : "must be one of the listed options";
    case "link":
      return LINK.test(String(value).trim()) ? null : "must be a URL starting with https://, /, mailto: or tel:";
    default:
      return null;
  }
}

/** The value shown inside an input for a stored cell value. */
export function cellToInputText(value: MatrixCellValue | undefined): string {
  if (value === null || value === undefined || typeof value === "boolean") return "";
  return String(value);
}

/**
 * Parses tab-separated clipboard text from Excel, Google Sheets or Numbers.
 * Handles quoted cells, which spreadsheets use for values containing tabs, quotes or line breaks.
 */
export function parseClipboardTable(text: string): Array<Array<string>> {
  const rows: Array<Array<string>> = [];
  let row: Array<string> = [];
  let cell = "";
  let inQuotes = false;
  const input = text.replace(/\r\n?/g, "\n").replace(/\n$/, "");

  for (let i = 0; i < input.length; i++) {
    const ch = input[i];
    if (inQuotes) {
      if (ch === '"' && input[i + 1] === '"') {
        cell += '"';
        i++;
      } else if (ch === '"') {
        inQuotes = false;
      } else {
        cell += ch;
      }
    } else if (ch === '"' && cell === "") {
      inQuotes = true;
    } else if (ch === "\t") {
      row.push(cell);
      cell = "";
    } else if (ch === "\n") {
      row.push(cell);
      rows.push(row);
      row = [];
      cell = "";
    } else {
      cell += ch;
    }
  }
  row.push(cell);
  rows.push(row);
  return rows;
}

/** True when clipboard text looks like more than one cell. */
export function isMultiCellPaste(text: string): boolean {
  const trimmed = text.replace(/\r?\n$/, "");
  return trimmed.includes("\t") || trimmed.includes("\n");
}

/** One-line summary used in collection views and block labels, e.g. "3 rows: Arc desk lamp, Small, 49 …". */
export function summarizeMatrix(value: unknown, maxLength = 80): string {
  const matrix = value as MatrixValue | undefined;
  if (!matrix || !Array.isArray(matrix.rows) || matrix.rows.length === 0) return "";
  const first = matrix.rows.find((r) => r && Object.values(r.cells ?? {}).some((c) => !isEmptyCell(c)));
  const preview = first
    ? [first.label, ...Object.values(first.cells).map((c) => (c === true ? "Yes" : isEmptyCell(c) ? "" : String(c)))]
        .filter((p) => p && String(p).trim() !== "")
        .join(", ")
    : "";
  const count = `${matrix.rows.length} ${matrix.rows.length === 1 ? "row" : "rows"}`;
  const text = matrix.caption ? `${matrix.caption} (${count})` : preview ? `${count}: ${preview}` : count;
  return text.length > maxLength ? text.slice(0, maxLength - 1).trimEnd() + "…" : text;
}
