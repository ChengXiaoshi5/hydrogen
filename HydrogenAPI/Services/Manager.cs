using HydrogenAPI.Data;
using HydrogenAPI.Models;

namespace HydrogenAPI.Services
{
    public class Manager
    {
        private readonly AppDbContext _context;

        public Manager(AppDbContext context)
        {
            _context = context;
        }

        public HydrogenSupply AddSupply(HydrogenSupply supply)
        {
            // Пока проверяем свободный расход и сохраняем подачу, сеть не должна измениться.
            using var transaction = _context.Database.BeginTransaction();
            CheckSupply(supply);

            _context.Supplies.Add(supply);
            _context.SaveChanges();
            transaction.Commit();
            return supply;
        }

        public void UpdateSupply(int id, HydrogenSupply supply)
        {
            using var transaction = _context.Database.BeginTransaction();
            var existing = _context.Supplies.Find(id);
            if (existing == null)
            {
                throw new KeyNotFoundException("Подача не найдена.");
            }

            CheckSupply(supply, id);
            existing.SourceId = supply.SourceId;
            existing.ConsumerId = supply.ConsumerId;
            existing.FlowRate = supply.FlowRate;

            _context.SaveChanges();
            transaction.Commit();
        }

        // При PUT исключаем старый расход редактируемой строки из обеих сумм.
        public decimal GetUsedFlow(int sourceId, int exceptId = 0)
        {
            return _context.Supplies
                .Where(s => s.SourceId == sourceId && s.Id != exceptId)
                .Sum(s => s.FlowRate);
        }

        public decimal GetReceivedFlow(int consumerId, int exceptId = 0)
        {
            return _context.Supplies
                .Where(s => s.ConsumerId == consumerId && s.Id != exceptId)
                .Sum(s => s.FlowRate);
        }

        private void CheckSupply(HydrogenSupply supply, int exceptId = 0)
        {
            if (supply.FlowRate <= 0)
            {
                throw new ArgumentException("Расход должен быть больше нуля.");
            }

            var source = _context.Sources.Find(supply.SourceId);
            if (source == null)
            {
                throw new KeyNotFoundException("Источник не найден.");
            }

            var consumer = _context.Consumers.Find(supply.ConsumerId);
            if (consumer == null)
            {
                throw new KeyNotFoundException("Потребитель не найден.");
            }

            if (_context.Supplies.Any(s => s.Id != exceptId
                && s.SourceId == supply.SourceId && s.ConsumerId == supply.ConsumerId))
            {
                throw new InvalidOperationException("Такая связь уже есть. Измените расход через PUT.");
            }

            decimal used = GetUsedFlow(source.Id, exceptId);
            if (!source.CanSupply(supply.FlowRate, used))
            {
                throw new InvalidOperationException("У источника недостаточно свободного газа.");
            }

            decimal received = GetReceivedFlow(consumer.Id, exceptId);
            if (supply.FlowRate > consumer.CalculateDeficit(received))
            {
                throw new InvalidOperationException("Подача превысит потребность установки.");
            }
        }

        public decimal? CalculateMixedPurity(decimal totalFlow, decimal hydrogen)
        {
            if (totalFlow == 0)
            {
                return null;
            }

            return hydrogen / totalFlow * 100;
        }

        public List<ConsumerBalance> GetConsumerBalances()
        {
            // Для каждой подачи нужна чистота соответствующего источника.
            var flows = _context.Supplies
                .Join(_context.Sources,
                    supply => supply.SourceId,
                    source => source.Id,
                    (supply, source) => new
                    {
                        supply.ConsumerId,
                        supply.FlowRate,
                        Hydrogen = supply.CalculateHydrogenAmount(source)
                    })
                .ToList();

            // GroupJoin сохраняет в отчёте даже потребителей без подач.
            var consumers = _context.Consumers.OrderBy(c => c.Id).ToList();
            return consumers.GroupJoin(flows,
                consumer => consumer.Id,
                flow => flow.ConsumerId,
                (consumer, incoming) =>
                {
                    decimal total = incoming.Sum(flow => flow.FlowRate);
                    decimal hydrogen = incoming.Sum(flow => flow.Hydrogen);
                    decimal? purity = CalculateMixedPurity(total, hydrogen);

                    return new ConsumerBalance
                    {
                        ConsumerId = consumer.Id,
                        Name = consumer.Name,
                        RequiredFlow = consumer.RequiredFlow,
                        ActualFlow = total,
                        Deficit = consumer.CalculateDeficit(total),
                        MinPurity = consumer.MinPurity,
                        ActualPurity = purity,
                        RequiredHydrogen = consumer.CalculateRequiredHydrogen(),
                        ActualHydrogen = hydrogen,
                        IsSatisfied = consumer.IsSatisfied(total, purity)
                    };
                })
                .ToList();
        }

        public decimal CalculateFreshConsumption()
        {
            return _context.Supplies
                .Join(_context.Sources,
                    supply => supply.SourceId,
                    source => source.Id,
                    (supply, source) => new { supply.FlowRate, source.IsFresh })
                .Where(flow => flow.IsFresh)
                .Sum(flow => flow.FlowRate);
        }

        public decimal? CalculateSavings(List<ConsumerBalance> balances, decimal freshFlow)
        {
            // Нехватку газа или недостаточную чистоту нельзя считать экономией.
            if (balances.Count == 0 || balances.Any(b => !b.IsSatisfied))
            {
                return null;
            }

            decimal baseline = balances.Sum(b => b.RequiredFlow);
            return baseline - freshFlow;
        }
    }
}
