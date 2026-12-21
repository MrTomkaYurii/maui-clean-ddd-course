namespace Basics.Step12;

public class DataManager
{
    private readonly List<(int S, int U, int F)> _items = [];

    public bool SaveData(int s, int u, int f)
    {
        if (f == 1 && _items.Count(i => i.S == s && i.F == 1) >= 12)
        {
            return false;
        }

        _items.Add((s, u, f));
        return true;
    }
}
