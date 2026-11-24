using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Strings;
using ProWorks.Umbraco.MatrixEditor.Models;
using ProWorks.Umbraco.MatrixEditor.Serialization;

namespace ProWorks.Umbraco.MatrixEditor.PropertyEditors;

/// <summary>
/// Normalises posted values (dropping empty cells, storing nothing for an empty matrix)
/// and validates them on the server, so API and import writes get the same checks as the backoffice.
/// </summary>
public sealed class MatrixDataValueEditor : DataValueEditor
{
    public MatrixDataValueEditor(
        IShortStringHelper shortStringHelper,
        IJsonSerializer jsonSerializer,
        IIOHelper ioHelper,
        DataEditorAttribute attribute)
        : base(shortStringHelper, jsonSerializer, ioHelper, attribute)
    {
        Validators.Add(new MatrixValueValidator());
    }

    public override IValueRequiredValidator RequiredValidator { get; } = new MatrixRequiredValidator();

    public override object? FromEditor(ContentPropertyData editorValue, object? currentValue)
    {
        MatrixStoredValue? value = MatrixStoredValue.Parse(editorValue.Value);
        if (value is null || !value.HasContent())
        {
            return null;
        }

        foreach (MatrixStoredRow row in value.Rows)
        {
            row.Cells = row.Cells
                .Where(c => !MatrixStoredRow.IsEmpty(c.Value))
                .ToDictionary(c => c.Key, c => c.Value);
            if (string.IsNullOrWhiteSpace(row.Label))
            {
                row.Label = null;
            }
        }

        if (string.IsNullOrWhiteSpace(value.Caption))
        {
            value.Caption = null;
        }

        if (string.IsNullOrWhiteSpace(value.Footnote))
        {
            value.Footnote = null;
        }

        if (value.Columns is { Count: 0 })
        {
            value.Columns = null;
        }

        return value.Serialize();
    }

    private sealed class MatrixRequiredValidator : IValueRequiredValidator
    {
        public IEnumerable<ValidationResult> ValidateRequired(object? value, string valueType)
        {
            if (MatrixStoredValue.Parse(value)?.HasContent() != true)
            {
                yield return new ValidationResult("#validation_invalidEmpty", ["value"]);
            }
        }
    }

    private sealed class MatrixValueValidator : IValueValidator
    {
        public IEnumerable<ValidationResult> Validate(object? value, string? valueType, object? dataTypeConfiguration, PropertyValidationContext validationContext)
        {
            MatrixStoredValue? stored = MatrixStoredValue.Parse(value);
            if (stored is null || !stored.HasContent())
            {
                yield break;
            }

            var config = dataTypeConfiguration as MatrixConfiguration ?? new MatrixConfiguration();
            if (config.ManageRows && config.MinRows > 0 && stored.Rows.Count < config.MinRows)
            {
                yield return new ValidationResult($"Needs at least {config.MinRows} rows.", ["value"]);
            }

            if (config.ManageRows && config.MaxRows > 0 && stored.Rows.Count > config.MaxRows)
            {
                yield return new ValidationResult($"Can have at most {config.MaxRows} rows.", ["value"]);
            }

            Matrix matrix = MatrixFactory.Create(config, stored);
            foreach (MatrixRow row in matrix.Rows.Where(r => r.Index < stored.Rows.Count && stored.Rows[r.Index].HasContent()))
            {
                foreach (MatrixCell cell in row.Cells.Where(c => c.Error is not null))
                {
                    string rowName = row.Label ?? $"Row {row.Index + 1}";
                    string columnName = string.IsNullOrWhiteSpace(cell.Column.Label) ? $"Column {cell.Column.Index + 1}" : cell.Column.Label;
                    yield return new ValidationResult($"{rowName}, {columnName}: {cell.Error}", ["value"]);
                }
            }
        }
    }
}
