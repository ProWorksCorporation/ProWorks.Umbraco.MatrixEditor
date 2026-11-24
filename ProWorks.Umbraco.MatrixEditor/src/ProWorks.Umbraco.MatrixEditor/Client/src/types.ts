export const MATRIX_EDITOR_SCHEMA_ALIAS = "ProWorks.Umbraco.MatrixEditor";
export const MATRIX_EDITOR_UI_ALIAS = "ProWorks.Umbraco.MatrixEditor.PropertyEditorUi";
export const MATRIX_EDITOR_COLUMNS_UI_ALIAS = "ProWorks.Umbraco.MatrixEditor.PropertyEditorUi.Columns";
export const MATRIX_EDITOR_ROW_LABELS_UI_ALIAS = "ProWorks.Umbraco.MatrixEditor.PropertyEditorUi.RowLabels";

export type MatrixColumnType = "text" | "textarea" | "number" | "currency" | "checkbox" | "date" | "dropdown" | "link";
export type MatrixAlignment = "start" | "center" | "end";

/** A column defined on the data type ("columns" setting). */
export interface MatrixColumnConfig {
  /** Stable identifier. Cell values are stored against this, so labels can change freely. */
  key: string;
  label: string;
  type: MatrixColumnType;
  required?: boolean;
  highlight?: boolean;
  placeholder?: string;
  align?: MatrixAlignment;
  defaultValue?: string;
  /** Dropdown options. */
  options?: Array<string>;
  /** ISO 4217 currency code for currency columns, e.g. "USD". */
  currency?: string;
}

/** A column an editor added to one matrix (only when "Editors can add columns" is on). */
export interface MatrixEditorColumn {
  key: string;
  label: string;
}

export type MatrixCellValue = string | number | boolean | null;

export interface MatrixRowValue {
  /** Only stored when editors can edit row labels. */
  label?: string;
  cells: Record<string, MatrixCellValue>;
}

/** The stored value of the Matrix property editor. */
export interface MatrixValue {
  caption?: string;
  footnote?: string;
  columns?: Array<MatrixEditorColumn>;
  rows: Array<MatrixRowValue>;
}

/** A column as the editor sees it: configured or editor-added. */
export interface MatrixResolvedColumn extends MatrixColumnConfig {
  editorDefined: boolean;
}

export const MATRIX_COLUMN_TYPES: Array<{ value: MatrixColumnType; name: string }> = [
  { value: "text", name: "Text" },
  { value: "textarea", name: "Multi-line text" },
  { value: "number", name: "Number" },
  { value: "currency", name: "Currency" },
  { value: "checkbox", name: "Checkbox (yes/no)" },
  { value: "date", name: "Date" },
  { value: "dropdown", name: "Dropdown" },
  { value: "link", name: "Link (URL)" },
];
