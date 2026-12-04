using System.ComponentModel;

namespace FoodGuideApp.Models;

public class TourPoiDisplayItem : INotifyPropertyChanged
{
    private bool isSelected;

    public int Order { get; set; }
    public int PoiId { get; set; }
    public string DisplayName { get; set; } = "";
    public string SegmentDistance { get; set; } = "";
    public string DetailsLabel { get; set; } = "";

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            if (isSelected == value)
                return;
            isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
