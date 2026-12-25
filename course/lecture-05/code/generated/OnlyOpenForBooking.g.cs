public partial bool OnlyOpenForBooking
{
    get => field;
    set
    {
        if (!EqualityComparer<bool>.Default.Equals(field, value))
        {
            OnOnlyOpenForBookingChanging(value);
            OnOnlyOpenForBookingChanging(default, value);
            OnPropertyChanging(__KnownINotifyPropertyChangingArgs.OnlyOpenForBooking);
            OnPropertyChanging(__KnownINotifyPropertyChangingArgs.EmptyMessage);
            field = value;
            OnOnlyOpenForBookingChanged(value);
            OnOnlyOpenForBookingChanged(default, value);
            OnPropertyChanged(__KnownINotifyPropertyChangedArgs.OnlyOpenForBooking);
            OnPropertyChanged(__KnownINotifyPropertyChangedArgs.EmptyMessage);
        }
    }
}

partial void OnOnlyOpenForBookingChanging(bool value);
partial void OnOnlyOpenForBookingChanged(bool value);
