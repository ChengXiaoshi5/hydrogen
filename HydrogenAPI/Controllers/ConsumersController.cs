using HydrogenAPI.Data;
using HydrogenAPI.Models;
using HydrogenAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HydrogenAPI.Controllers
{
    [ApiController]
    [Route("api/consumers")]
    public class ConsumersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly Manager _manager;

        public ConsumersController(AppDbContext context, Manager manager)
        {
            _context = context;
            _manager = manager;
        }

        [HttpGet]
        public List<HydrogenConsumer> GetAll()
        {
            return _context.Consumers.OrderBy(item => item.Id).ToList();
        }

        [HttpGet("{id:int}")]
        public ActionResult<HydrogenConsumer> GetById(int id)
        {
            var consumer = _context.Consumers.Find(id);
            if (consumer == null)
            {
                return NotFound("Потребитель не найден.");
            }

            return Ok(consumer);
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        public ActionResult<HydrogenConsumer> Create([FromBody] HydrogenConsumer consumer)
        {
            var error = CheckConsumer(consumer);
            if (error != null)
            {
                return BadRequest(error);
            }

            _context.Consumers.Add(consumer);
            _context.SaveChanges();
            return CreatedAtAction(nameof(GetById), new { id = consumer.Id }, consumer);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "admin")]
        public IActionResult Update(int id, [FromBody] HydrogenConsumer consumer)
        {
            var error = CheckConsumer(consumer);
            if (error != null)
            {
                return BadRequest(error);
            }

            using var transaction = _context.Database.BeginTransaction();
            var existing = _context.Consumers.Find(id);
            if (existing == null)
            {
                return NotFound("Потребитель не найден.");
            }

            if (consumer.RequiredFlow < _manager.GetReceivedFlow(id))
            {
                return Conflict("Потребитель уже получает больше газа. Сначала уменьшите подачи.");
            }

            existing.Name = consumer.Name;
            existing.RequiredFlow = consumer.RequiredFlow;
            existing.MinPurity = consumer.MinPurity;

            _context.SaveChanges();
            transaction.Commit();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "admin")]
        public IActionResult Delete(int id)
        {
            using var transaction = _context.Database.BeginTransaction();
            var consumer = _context.Consumers.Find(id);
            if (consumer == null)
            {
                return NotFound("Потребитель не найден.");
            }

            if (_context.Supplies.Any(supply => supply.ConsumerId == id))
            {
                return Conflict("Сначала удалите связанные подачи.");
            }

            _context.Consumers.Remove(consumer);
            _context.SaveChanges();
            transaction.Commit();
            return NoContent();
        }

        private string? CheckConsumer(HydrogenConsumer consumer)
        {
            if (string.IsNullOrWhiteSpace(consumer.Name))
            {
                return "Укажите название потребителя.";
            }

            if (consumer.RequiredFlow <= 0)
            {
                return "Требуемый расход должен быть больше нуля.";
            }

            if (consumer.MinPurity < 0 || consumer.MinPurity > 100)
            {
                return "Чистота должна быть от 0 до 100%.";
            }

            return null;
        }
    }
}
