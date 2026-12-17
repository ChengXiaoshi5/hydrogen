namespace HydrogenAPI.Models
{
    public class HydrogenSupply
    {
        public int Id { get; internal set; }
        public int SourceId { get; set; }
        public int ConsumerId { get; set; }
        public decimal FlowRate { get; set; } // расход газа по одной связи, нм³/ч

        public decimal CalculateHydrogenAmount(HydrogenSource source)
        {
            return FlowRate * (source.Purity / 100);
        }

        public decimal CalculateImpurityAmount(HydrogenSource source)
        {
            return FlowRate - CalculateHydrogenAmount(source);
        }
    }
}
