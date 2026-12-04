namespace HomeMindOrange1.ViewModels
{
    // One device category the technician can choose as a specialty
    public class SpecialtyOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    // Data for the shared multi-select specialty dropdown (_SpecialtyPicker partial)
    public class SpecialtyPickerViewModel
    {
        public string Id { get; set; } = "specialtyPicker";
        public string FieldName { get; set; } = "specialtyCategoryIds";
        public List<SpecialtyOption> Options { get; set; } = new();
        public List<int> SelectedIds { get; set; } = new();
        public string? Error { get; set; }
    }
}
