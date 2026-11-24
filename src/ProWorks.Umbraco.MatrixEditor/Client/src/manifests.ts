import {
  MATRIX_EDITOR_COLUMNS_UI_ALIAS,
  MATRIX_EDITOR_ROW_LABELS_UI_ALIAS,
  MATRIX_EDITOR_SCHEMA_ALIAS,
  MATRIX_EDITOR_UI_ALIAS,
} from "./types.js";

const integer = (min: number) => ({ propertyEditorUiAlias: "Umb.PropertyEditorUi.Integer", config: [{ alias: "min", value: min }] });
const toggle = { propertyEditorUiAlias: "Umb.PropertyEditorUi.Toggle" };

export const manifests: Array<UmbExtensionManifest> = [
  {
    type: "propertyEditorSchema",
    name: "Matrix Property Editor Schema",
    alias: MATRIX_EDITOR_SCHEMA_ALIAS,
    meta: {
      defaultPropertyEditorUiAlias: MATRIX_EDITOR_UI_ALIAS,
      settings: {
        properties: [
          {
            alias: "columns",
            label: "Columns",
            description: "The columns of the matrix. Each column has a type that controls the input editors see and the value you get in code.",
            propertyEditorUiAlias: MATRIX_EDITOR_COLUMNS_UI_ALIAS,
          },
          {
            alias: "rows",
            label: "Number of rows",
            description: "How many rows the matrix has. When editors can manage rows, this is the starting number of rows.",
            ...integer(1),
          },
          {
            alias: "manageRows",
            label: "Editors can manage rows",
            description: "Let editors add, duplicate, remove and reorder rows, and paste extra rows from a spreadsheet.",
            ...toggle,
          },
          {
            alias: "minRows",
            label: "Minimum rows",
            description: "Lower limit when editors can manage rows. Leave at 0 for no limit.",
            ...integer(0),
          },
          {
            alias: "maxRows",
            label: "Maximum rows",
            description: "Upper limit when editors can manage rows. Leave at 0 for no limit.",
            ...integer(0),
          },
          {
            alias: "manageColumns",
            label: "Editors can add columns",
            description: "Let editors add their own text columns after the ones defined above.",
            ...toggle,
          },
          {
            alias: "showRowLabels",
            label: "Show row labels",
            description: "Show a label at the start of each row.",
            ...toggle,
          },
          {
            alias: "editableRowLabels",
            label: "Editors can edit row labels",
            description: "Store a label on each row, so editors can type it and it moves with the row when reordered.",
            ...toggle,
          },
          {
            alias: "rowLabels",
            label: "Row labels",
            description: "Labels for each row, by position.",
            propertyEditorUiAlias: MATRIX_EDITOR_ROW_LABELS_UI_ALIAS,
          },
          {
            alias: "allowCaption",
            label: "Caption and footnote",
            description: "Let editors add a caption (the table's title) and a footnote for fine print.",
            ...toggle,
          },
        ],
        defaultData: [
          {
            alias: "columns",
            value: [
              { key: "c1", label: "Column 1", type: "text" },
              { key: "c2", label: "Column 2", type: "text" },
            ],
          },
          { alias: "rows", value: 2 },
          { alias: "manageRows", value: false },
          { alias: "minRows", value: 0 },
          { alias: "maxRows", value: 0 },
          { alias: "manageColumns", value: false },
          { alias: "showRowLabels", value: false },
          { alias: "editableRowLabels", value: false },
          { alias: "allowCaption", value: false },
        ],
      },
    },
  },
  {
    type: "propertyEditorUi",
    alias: MATRIX_EDITOR_UI_ALIAS,
    name: "Matrix Property Editor UI",
    element: () => import("./property-editor-ui-matrix.element.js"),
    meta: {
      label: "Matrix",
      icon: "icon-grid",
      group: "lists",
      propertyEditorSchemaAlias: MATRIX_EDITOR_SCHEMA_ALIAS,
      supportsReadOnly: true,
    },
  },
  {
    type: "propertyEditorUi",
    alias: MATRIX_EDITOR_COLUMNS_UI_ALIAS,
    name: "Matrix Columns Configuration Property Editor UI",
    element: () => import("./property-editor-ui-matrix-columns.element.js"),
    meta: { label: "Matrix columns", icon: "icon-tag", group: "common" },
  },
  {
    type: "propertyEditorUi",
    alias: MATRIX_EDITOR_ROW_LABELS_UI_ALIAS,
    name: "Matrix Row Labels Configuration Property Editor UI",
    element: () => import("./property-editor-ui-matrix-row-labels.element.js"),
    meta: { label: "Matrix row labels", icon: "icon-tag", group: "common" },
  },
  // Collection view summary (Umbraco 17.5+; ignored on earlier versions).
  {
    type: "valueSummary",
    kind: "default",
    alias: "ProWorks.Umbraco.MatrixEditor.ValueSummary",
    name: "Matrix Value Summary",
    forValueType: MATRIX_EDITOR_SCHEMA_ALIAS,
    element: () => import("./value-summary.element.js"),
  } as unknown as UmbExtensionManifest,
  // Block label filter: {umbValue: alias | matrix}
  {
    type: "ufmFilter",
    alias: "ProWorks.Umbraco.MatrixEditor.UfmFilter",
    name: "Matrix UFM Filter",
    api: () => import("./matrix.ufm-filter.js"),
    meta: { alias: "matrix" },
  } as unknown as UmbExtensionManifest,
];
