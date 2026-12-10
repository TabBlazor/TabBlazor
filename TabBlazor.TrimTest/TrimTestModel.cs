using System.ComponentModel.DataAnnotations;
using TabBlazor;

namespace TabBlazor.TrimTest;

public class TrimTestOrder
{
    public int Id { get; set; }
    [Required] public string Name { get; set; } = "";
    public TrimTestStatus Status { get; set; }
    public decimal Total { get; set; }
}

public enum TrimTestStatus
{
    Open,
    [Display(Name = "Sent to customer")] Shipped
}

public static class TrimTestFlags
{
    public static IFlagType Sweden { get; } =
        new TablerFlag("<rect width=\"16\" height=\"10\" fill=\"#005293\"/>", 16, 10, new Country("Sweden", "SE", "SWE", 752));
}
