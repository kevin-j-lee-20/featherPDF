namespace PdfReaderApp.Models;

public sealed class CheckboxFormFieldViewModel : PdfFormFieldViewModel
{
    private bool _isChecked;

    public CheckboxFormFieldViewModel(PdfFormField field) : base(field)
    {
        _isChecked = field.BoolValue;
    }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            SetProperty(ref _isChecked, value);
            MarkDirty();
        }
    }

    public override FormFieldType FieldType => FormFieldType.Checkbox;

    public override void LoadFromDescriptor()
    {
        _isChecked = Field.BoolValue;
        OnPropertyChanged(nameof(IsChecked));
        ClearDirty();
    }

    public override void PushValueToDescriptor()
    {
        Field.BoolValue = IsChecked;
    }
}
