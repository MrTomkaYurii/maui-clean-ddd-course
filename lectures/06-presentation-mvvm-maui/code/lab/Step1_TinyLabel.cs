using System.ComponentModel;

namespace GymBooking.Screens.Lab.Step1;

/// <summary>
/// Напис на екрані й «рушій прив'язки» в двадцяти рядках. Робить те саме, що MAUI:
/// читає властивість один раз і перечитує її, лише коли джерело повідомило про зміну.
/// </summary>
public sealed class TinyLabel
{
    private readonly object _source;
    private readonly string _property;

    public TinyLabel(object source, string property)
    {
        (_source, _property) = (source, property);
        Read();

        if (source is INotifyPropertyChanged observable)
        {
            observable.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == _property)
                {
                    Read();
                }
            };
        }
    }

    public string Text { get; private set; } = "";

    public int Reads { get; private set; }

    private void Read()
    {
        Text = (string)_source.GetType().GetProperty(_property)!.GetValue(_source)!;
        Reads++;
    }
}
