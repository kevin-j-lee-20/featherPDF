using System.Collections;
using System.Runtime.CompilerServices;
using PdfReaderApp.Models;
using PdfSharp.Pdf;
using PdfSharp.Pdf.AcroForms;
using PdfSharp.Pdf.Annotations;
using PdfSharp.Pdf.Advanced;

namespace PdfReaderApp.Services;

public static class PdfFormService
{
    public static IReadOnlyList<PdfFormField> ExtractFields(PdfDocument document)
    {
        var result = new List<PdfFormField>();
        
        // Extract fields directly from page annotations
        for (var pageIndex = 0; pageIndex < document.Pages.Count; pageIndex++)
        {
            var page = document.Pages[pageIndex];
            if (page.Annotations == null || page.Annotations.Count == 0)
            {
                continue;
            }

            foreach (PdfAnnotation annotation in page.Annotations)
            {
                if (!IsWidgetAnnotation(annotation))
                {
                    continue;
                }

                if (!TryGetBounds(annotation, out var bounds))
                {
                    continue;
                }

                var field = CreateFieldFromAnnotation(annotation, pageIndex, bounds);
                if (field != null)
                {
                    result.Add(field);
                }
            }
        }

        return result;
    }

    private static PdfFormField? CreateFieldFromAnnotation(PdfAnnotation annotation, int pageIndex, PdfBounds bounds)
    {
        var fieldType = ResolveFieldTypeFromAnnotation(annotation);
        var name = annotation.Elements.GetString("/T") ?? $"Field_{pageIndex}_{bounds.Left:0}";
        
        return new PdfFormField
        {
            Name = name,
            FieldType = fieldType,
            PageIndex = pageIndex,
            Bounds = bounds,
            TextValue = ExtractTextValueFromAnnotation(annotation),
            BoolValue = ExtractBoolValueFromAnnotation(annotation),
            Options = ExtractOptionsFromAnnotation(annotation)
        };
    }

    private static FormFieldType ResolveFieldTypeFromAnnotation(PdfAnnotation annotation)
    {
        var fieldTypeName = annotation.Elements.GetName("/FT");
        
        // If no field type, check parent
        if (string.IsNullOrEmpty(fieldTypeName) && annotation.Elements.TryGetValue("/Parent", out var parentItem))
        {
            if (parentItem is PdfReference parentRef && parentRef.Value is PdfDictionary parentDict)
            {
                fieldTypeName = parentDict.Elements.GetName("/FT");
            }
            else if (parentItem is PdfDictionary parentDictDirect)
            {
                fieldTypeName = parentDictDirect.Elements.GetName("/FT");
            }
        }
        
        return fieldTypeName switch
        {
            "/Btn" => FormFieldType.Checkbox,
            "/Ch" => annotation.Elements.GetInteger("/Ff") switch
            {
                int flags when (flags & 0x20000) == 0 => FormFieldType.ComboBox,
                _ => FormFieldType.ListBox
            },
            "/Tx" => FormFieldType.Text,
            _ => FormFieldType.Text
        };
    }

    private static string? ExtractTextValueFromAnnotation(PdfAnnotation annotation)
    {
        if (annotation.Elements.TryGetValue("/V", out var raw))
        {
            return raw switch
            {
                PdfString s => s.Value,
                PdfName n => n.Value.TrimStart('/'),
                _ => null
            };
        }
        return null;
    }

    private static bool ExtractBoolValueFromAnnotation(PdfAnnotation annotation)
    {
        if (annotation.Elements.TryGetValue("/V", out var item) && item is PdfName name)
        {
            return !string.Equals(name.Value, "/Off", StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }

    private static IReadOnlyList<string> ExtractOptionsFromAnnotation(PdfAnnotation annotation)
    {
        if (!annotation.Elements.TryGetValue("/Opt", out var optItem))
        {
            return Array.Empty<string>();
        }

        if (optItem is PdfArray array)
        {
            var values = new List<string>(array.Elements.Count);
            foreach (var item in array.Elements)
            {
                switch (item)
                {
                    case PdfString s:
                        values.Add(s.Value);
                        break;
                    case PdfArray tuple when tuple.Elements.Count > 0 && tuple.Elements[0] is PdfString str:
                        values.Add(str.Value);
                        break;
                    case PdfName optName:
                        values.Add(optName.Value.TrimStart('/'));
                        break;
                }
            }
            return values;
        }

        return Array.Empty<string>();
    }

    private static bool IsWidgetAnnotation(PdfAnnotation annotation)
    {
        var subtype = annotation.Elements.GetName("/Subtype");
        return string.Equals(subtype, "/Widget", StringComparison.Ordinal);
    }

    private static bool TryGetBounds(PdfAnnotation annotation, out PdfBounds bounds)
    {
        var rect = annotation.Elements.GetRectangle("/Rect");
        if (rect == null)
        {
            bounds = default;
            return false;
        }

        bounds = new PdfBounds(rect.X1, rect.Y1, rect.X2, rect.Y2);
        return true;
    }

    private static PdfAcroField? ResolveField(
        PdfAnnotation annotation,
        Dictionary<PdfDictionary, PdfAcroField> referenceLookup,
        Dictionary<string, PdfAcroField> nameLookup)
    {
        if (annotation.Elements.TryGetValue("/Parent", out var parentItem))
        {
            if (TryResolveDictionary(parentItem, out var parentDict) &&
                referenceLookup.TryGetValue(parentDict, out var fieldFromParent))
            {
                return fieldFromParent;
            }
        }

        var fieldName = annotation.Elements.GetString("/T");
        if (!string.IsNullOrEmpty(fieldName) && nameLookup.TryGetValue(fieldName, out var fieldByName))
        {
            return fieldByName;
        }

        return null;
    }

    private static bool TryResolveDictionary(PdfItem item, out PdfDictionary? dictionary)
    {
        switch (item)
        {
            case PdfDictionary dict:
                dictionary = dict;
                return true;
            case PdfReference reference when reference.Value is PdfDictionary dict:
                dictionary = dict;
                return true;
            default:
                dictionary = null;
                return false;
        }
    }

    private static Dictionary<PdfDictionary, PdfAcroField> BuildFieldReferenceLookup(IEnumerable<PdfAcroField> fields)
    {
        var comparer = new ReferenceEqualityComparer();
        var map = new Dictionary<PdfDictionary, PdfAcroField>(comparer);
        foreach (PdfAcroField field in fields)
        {
            AddFieldRecursive(field, map);
        }

        return map;
    }

    private static void AddFieldRecursive(PdfAcroField field, Dictionary<PdfDictionary, PdfAcroField> map)
    {
        if (field == null)
        {
            return;
        }

        if (!map.ContainsKey(field))
        {
            map[field] = field;
        }

        if (field.Fields == null || field.Fields.Count == 0)
        {
            return;
        }

        foreach (var item in field.Fields)
        {
            if (item is PdfAcroField child)
            {
                AddFieldRecursive(child, map);
            }
            else if (item is PdfReference reference && reference.Value is PdfDictionary dict)
            {
                var refChild = dict as PdfAcroField;
                AddFieldRecursive(refChild, map);
            }
        }
    }

    private static Dictionary<string, PdfAcroField> BuildFieldNameLookup(Dictionary<PdfDictionary, PdfAcroField> referenceLookup)
    {
        var map = new Dictionary<string, PdfAcroField>(StringComparer.Ordinal);
        foreach (var field in referenceLookup.Values)
        {
            if (!string.IsNullOrWhiteSpace(field.Name))
            {
                map[field.Name] = field;
            }
        }

        return map;
    }

    private static FormFieldType ResolveFieldType(PdfAcroField field)
    {
        var fieldTypeName = field.Elements.GetName("/FT");
        return fieldTypeName switch
        {
            "/Btn" => FormFieldType.Checkbox,
            "/Ch" => field.Elements.GetInteger("/Ff") switch
            {
                int flags when (flags & 0x20000) == 0 => FormFieldType.ComboBox,
                _ => FormFieldType.ListBox
            },
            _ => FormFieldType.Text
        };
    }

    private static string? ExtractTextValue(PdfAcroField field)
    {
        if (field.Elements.TryGetValue("/V", out var raw))
        {
            return raw switch
            {
                PdfString s => s.Value,
                PdfName n => n.Value.TrimStart('/'),
                _ => null
            };
        }

        return (field as PdfTextField)?.Text;
    }

    private static bool ExtractBoolValue(PdfAcroField field)
    {
        if (field.Elements.TryGetValue("/V", out var item) && item is PdfName name)
        {
            return !string.Equals(name.Value, "/Off", StringComparison.OrdinalIgnoreCase);
        }

        if (field is PdfCheckBoxField cb)
        {
            return cb.Checked;
        }

        return false;
    }

    private static IReadOnlyList<string> ExtractOptions(PdfAcroField field)
    {
        if (!field.Elements.TryGetValue("/Opt", out var optItem))
        {
            return Array.Empty<string>();
        }

        if (optItem is PdfArray array)
        {
            var values = new List<string>(array.Elements.Count);
            foreach (var item in array.Elements)
            {
                switch (item)
                {
                    case PdfString s:
                        values.Add(s.Value);
                        break;
                    case PdfArray tuple when tuple.Elements.Count > 0 && tuple.Elements[0] is PdfString str:
                        values.Add(str.Value);
                        break;
                    case PdfName optName:
                        values.Add(optName.Value.TrimStart('/'));
                        break;
                }
            }

            return values;
        }

        return Array.Empty<string>();
    }

    private sealed class ReferenceEqualityComparer : IEqualityComparer<PdfDictionary>
    {
        public bool Equals(PdfDictionary? x, PdfDictionary? y) => ReferenceEquals(x, y);

        public int GetHashCode(PdfDictionary obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
