namespace PdfReaderApp.Models;

public sealed class TextFormFieldViewModel : PdfFormFieldViewModel
{
    private string? _text;

    public TextFormFieldViewModel(PdfFormField field) : base(field)
    {
        _text = field.TextValue;
    }

    public string? Text
    {
        get => _text;
        set
        {
            SetProperty(ref _text, value);
            MarkDirty();
        }
    }

    public override FormFieldType FieldType => FormFieldType.Text;

    public override void LoadFromDescriptor()
    {
        _text = Field.TextValue;
        OnPropertyChanged(nameof(Text));
        ClearDirty();
    }

    public override void PushValueToDescriptor()
    {
        Field.TextValue = Text;
    }
}
