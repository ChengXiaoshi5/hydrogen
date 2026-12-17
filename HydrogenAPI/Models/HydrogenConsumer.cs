using System.Text.Json.Serialization;

namespace HydrogenAPI.Models
{
    public class HydrogenConsumer
    {
        public int Id { get; internal set; }
        public string Name { get; set; } = string.Empty;
        public decimal RequiredFlow { get; set; } // требуемый расход газа, нм³/ч
        [JsonRequired]
        public decimal MinPurity { get; set; } // минимальная чистота, %

        public decimal CalculateRequiredHydrogen()
        {
            return RequiredFlow * (MinPurity / 100);
        }

        public bool IsSatisfied(decimal actualFlow, decimal? actualPurity)
        {
            return actualFlow >= RequiredFlow && actualPurity >= MinPurity;
        }

        public decimal CalculateDeficit(decimal actualFlow)
        {
            return Math.Max(0, RequiredFlow - actualFlow);
        }
    }
}
