using HydrogenAPI.Data;
using HydrogenAPI.Models;
using HydrogenAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HydrogenAPI.Controllers
{
    [ApiController]
    [Route("api/sources")]
    public class SourcesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly Manager _manager;

        public SourcesController(AppDbContext context, Manager manager)
        {
            _context = context;
            _manager = manager;
        }

        [HttpGet]
        public List<HydrogenSource> GetAll()
        {
            return _context.Sources.OrderBy(item => item.Id).ToList();
        }

        [HttpGet("{id:int}")]
        public ActionResult<HydrogenSource> GetById(int id)
        {
            var source = _context.Sources.Find(id);
            if (source == null)
            {
                return NotFound("Источник не найден.");
            }

            return Ok(source);
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        public ActionResult<HydrogenSource> Create([FromBody] HydrogenSource source)
        {
            var error = CheckSource(source);
            if (error != null)
            {
                return BadRequest(error);
            }

            _context.Sources.Add(source);
            _context.SaveChanges();
            return CreatedAtAction(nameof(GetById), new { id = source.Id }, source);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "admin")]
        public IActionResult Update(int id, [FromBody] HydrogenSource source)
        {
            var error = CheckSource(source);
            if (error != null)
            {
                return BadRequest(error);
            }

            using var transaction = _context.Database.BeginTransaction();
            var existing = _context.Sources.Find(id);
            if (existing == null)
            {
                return NotFound("Источник не найден.");
            }

            if (source.FlowRate < _manager.GetUsedFlow(id))
            {
                return Conflict("Источник уже отдаёт больше газа. Сначала уменьшите подачи.");
            }

            existing.Name = source.Name;
            existing.FlowRate = source.FlowRate;
            existing.Purity = source.Purity;
            existing.IsFresh = source.IsFresh;

            _context.SaveChanges();
            transaction.Commit();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "admin")]
        public IActionResult Delete(int id)
        {
            using var transaction = _context.Database.BeginTransaction();
            var source = _context.Sources.Find(id);
            if (source == null)
            {
                return NotFound("Источник не найден.");
            }

            if (_context.Supplies.Any(supply => supply.SourceId == id))
            {
                return Conflict("Сначала удалите связанные подачи.");
            }

            _context.Sources.Remove(source);
            _context.SaveChanges();
            transaction.Commit();
            return NoContent();
        }

        private string? CheckSource(HydrogenSource source)
        {
            if (string.IsNullOrWhiteSpace(source.Name))
            {
                return "Укажите название источника.";
            }

            if (source.FlowRate <= 0)
            {
                return "Доступный расход должен быть больше нуля.";
            }

            if (source.Purity < 0 || source.Purity > 100)
            {
                return "Чистота должна быть от 0 до 100%.";
            }

            return null;
        }
    }
}
