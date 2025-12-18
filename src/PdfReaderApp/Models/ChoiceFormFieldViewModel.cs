using System.Collections.ObjectModel;

namespace PdfReaderApp.Models;

public sealed class ChoiceFormFieldViewModel : PdfFormFieldViewModel
{
    private string? _selectedOption;

    public ChoiceFormFieldViewModel(PdfFormField field) : base(field)
    {
        Options = new ObservableCollection<string>(field.Options);
        _selectedOption = field.TextValue;
    }

    public ObservableCollection<string> Options { get; }

    public string? SelectedOption
    {
        get => _selectedOption;
        set
        {
            SetProperty(ref _selectedOption, value);
            MarkDirty();
        }
    }

    public override FormFieldType FieldType => Field.FieldType;

    public override void LoadFromDescriptor()
    {
        _selectedOption = Field.TextValue;
        OnPropertyChanged(nameof(SelectedOption));
        ClearDirty();
    }

    public override void PushValueToDescriptor()
    {
        Field.TextValue = SelectedOption;
    }
}
