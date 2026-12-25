namespace Shop.Anemic;

public class AnemicOrder
{
    public List<AnemicLine> Lines { get; set; } = [];
    public decimal Total { get; set; }
    public string Status { get; set; } = "Draft";
}

public class AnemicLine
{
    public string Product { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
