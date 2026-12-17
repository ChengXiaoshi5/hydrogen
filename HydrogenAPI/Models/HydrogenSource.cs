using System.Text.Json.Serialization;

namespace HydrogenAPI.Models
{
    public class HydrogenSource
    {
        public int Id { get; internal set; }
        public string Name { get; set; } = string.Empty;
        public decimal FlowRate { get; set; } // доступный расход газа, нм³/ч
        [JsonRequired]
        public decimal Purity { get; set; } // доля водорода в процентах
        [JsonRequired]
        public bool IsFresh { get; set; }

        public decimal CalculateHydrogenAmount()
        {
            return FlowRate * (Purity / 100);
        }

        public decimal CalculateRemainingFlow(decimal usedFlow)
        {
            return FlowRate - usedFlow;
        }

        public bool CanSupply(decimal requestedFlow, decimal usedFlow)
        {
            return requestedFlow > 0 && requestedFlow <= CalculateRemainingFlow(usedFlow);
        }
    }
}
