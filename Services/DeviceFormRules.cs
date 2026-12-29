using HomeMindOrange1.ViewModels;
using Microsoft.AspNetCore.Mvc.ModelBinding;
namespace HomeMindOrange1.Services;

public static class DeviceFormRules
{
    public static void Validate(DeviceFormViewModel form, ModelStateDictionary errors)
    {
        if (form.PurchaseDate?.Date > JordanTime.Today) errors.AddModelError(nameof(form.PurchaseDate), "Purchase date cannot be in the future.");
        if (form.LastServiceDate?.Date > JordanTime.Today) errors.AddModelError(nameof(form.LastServiceDate), "Last service date cannot be in the future.");
        if (form.PurchaseDate.HasValue && form.WarrantyEndDate?.Date < form.PurchaseDate.Value.Date) errors.AddModelError(nameof(form.WarrantyEndDate), "Warranty expiry must be after purchase date.");
        if (!string.IsNullOrEmpty(form.MaintenanceInterval) && !new[] { "Every month", "Every 3 months", "Every 6 months", "Every year", "No schedule" }.Contains(form.MaintenanceInterval)) errors.AddModelError(nameof(form.MaintenanceInterval), "Choose a valid maintenance schedule.");
        if (!string.IsNullOrEmpty(form.ReminderLead) && !new[] { "On due date", "1 week", "2 weeks", "1 month" }.Contains(form.ReminderLead)) errors.AddModelError(nameof(form.ReminderLead), "Choose a valid reminder.");
    }
}
