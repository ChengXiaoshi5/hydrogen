namespace HydrogenAPI.Services
{
    // Одна строка отчёта. В базе её нет, значения пересчитываются при запросе.
    public class ConsumerBalance
    {
        public int ConsumerId { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal RequiredFlow { get; set; }
        public decimal ActualFlow { get; set; }
        public decimal Deficit { get; set; }
        public decimal MinPurity { get; set; }
        public decimal? ActualPurity { get; set; }
        public decimal RequiredHydrogen { get; set; }
        public decimal ActualHydrogen { get; set; }
        public bool IsSatisfied { get; set; }
    }
}
