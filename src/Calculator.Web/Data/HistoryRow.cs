namespace Calculator.Web.Data;

public sealed class HistoryRow
{
    public long Id { get; set; }
    public string UserId { get; set; } = "";
    public string Expression { get; set; } = "";
    public decimal Result { get; set; }
    public DateTime CreatedUtc { get; set; }
}
