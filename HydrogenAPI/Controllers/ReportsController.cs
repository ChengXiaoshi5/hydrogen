using HydrogenAPI.Data;
using HydrogenAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HydrogenAPI.Controllers
{
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly Manager _manager;

        public ReportsController(AppDbContext context, Manager manager)
        {
            _context = context;
            _manager = manager;
        }

        [HttpGet("supplies")]
        public IActionResult GetSupplies(int? sourceId, int? consumerId)
        {
            var report = _context.Supplies
                .Where(s => !sourceId.HasValue || s.SourceId == sourceId)
                .Where(s => !consumerId.HasValue || s.ConsumerId == consumerId)
                .Join(_context.Sources,
                    supply => supply.SourceId,
                    source => source.Id,
                    (supply, source) => new { supply, source })
                .Join(_context.Consumers,
                    item => item.supply.ConsumerId,
                    consumer => consumer.Id,
                    (item, consumer) => new { item.supply, item.source, consumer })
                .OrderBy(item => item.supply.Id)
                .Select(item => new
                {
                    item.supply.Id,
                    item.supply.SourceId,
                    SourceName = item.source.Name,
                    item.supply.ConsumerId,
                    ConsumerName = item.consumer.Name,
                    item.supply.FlowRate,
                    item.source.Purity,
                    item.source.IsFresh,
                    Hydrogen = item.supply.CalculateHydrogenAmount(item.source),
                    Impurities = item.supply.CalculateImpurityAmount(item.source)
                })
                .ToList();

            return Ok(report);
        }

        [HttpGet("source-load")]
        public IActionResult GetSourceLoad()
        {
            var sources = _context.Sources.OrderBy(s => s.Id).ToList();
            var supplies = _context.Supplies.ToList();

            var report = sources.GroupJoin(supplies,
                source => source.Id,
                supply => supply.SourceId,
                (source, outgoing) => new
                {
                    Source = source,
                    UsedFlow = outgoing.Sum(s => s.FlowRate)
                })
                .Select(item => new
                {
                    SourceId = item.Source.Id,
                    item.Source.Name,
                    item.Source.FlowRate,
                    item.UsedFlow,
                    RemainingFlow = item.Source.CalculateRemainingFlow(item.UsedFlow),
                    AvailableHydrogen = item.Source.CalculateHydrogenAmount()
                })
                .ToList();

            return Ok(report);
        }

        [HttpGet("consumers")]
        public IActionResult GetConsumers()
        {
            return Ok(_manager.GetConsumerBalances());
        }

        [HttpGet("low-purity")]
        public IActionResult GetLowPurity()
        {
            var report = _manager.GetConsumerBalances()
                .Where(row => row.ActualPurity.HasValue && row.ActualPurity < row.MinPurity)
                .Select(row => new
                {
                    row.ConsumerId,
                    row.Name,
                    row.MinPurity,
                    row.ActualPurity,
                    MissingPercentagePoints = row.MinPurity - row.ActualPurity
                })
                .ToList();

            return Ok(report);
        }

        [HttpGet("consumption")]
        public IActionResult GetConsumption()
        {
            var balances = _manager.GetConsumerBalances();
            decimal total = balances.Sum(b => b.ActualFlow);
            decimal baseline = balances.Sum(b => b.RequiredFlow);
            decimal fresh = _manager.CalculateFreshConsumption();
            decimal? savings = _manager.CalculateSavings(balances, fresh);

            return Ok(new
            {
                TotalFlow = total,
                FreshFlow = fresh,
                SecondaryFlow = total - fresh,
                BaselineFreshFlow = baseline,
                AllSatisfied = savings.HasValue,
                Savings = savings,
                SavingsPercent = baseline > 0 ? savings / baseline * 100 : null
            });
        }
    }
}
