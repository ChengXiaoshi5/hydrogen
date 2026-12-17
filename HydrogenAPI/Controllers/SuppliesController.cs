using HydrogenAPI.Data;
using HydrogenAPI.Models;
using HydrogenAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HydrogenAPI.Controllers
{
    [ApiController]
    [Route("api/supplies")]
    public class SuppliesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly Manager _manager;

        public SuppliesController(AppDbContext context, Manager manager)
        {
            _context = context;
            _manager = manager;
        }

        [HttpGet]
        public List<HydrogenSupply> GetAll()
        {
            return _context.Supplies.OrderBy(s => s.Id).ToList();
        }

        [HttpGet("{id:int}")]
        public ActionResult<HydrogenSupply> GetById(int id)
        {
            var supply = _context.Supplies.Find(id);
            if (supply == null)
            {
                return NotFound("Подача не найдена.");
            }

            return Ok(supply);
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        public ActionResult<HydrogenSupply> Create([FromBody] HydrogenSupply supply)
        {
            try
            {
                var created = _manager.AddSupply(supply);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (ArgumentException exception)
            {
                return BadRequest(exception.Message);
            }
            catch (KeyNotFoundException exception)
            {
                return NotFound(exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                return Conflict(exception.Message);
            }
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "admin")]
        public IActionResult Update(int id, [FromBody] HydrogenSupply supply)
        {
            try
            {
                _manager.UpdateSupply(id, supply);
                return NoContent();
            }
            catch (ArgumentException exception)
            {
                return BadRequest(exception.Message);
            }
            catch (KeyNotFoundException exception)
            {
                return NotFound(exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                return Conflict(exception.Message);
            }
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "admin")]
        public IActionResult Delete(int id)
        {
            var supply = _context.Supplies.Find(id);
            if (supply == null)
            {
                return NotFound("Подача не найдена.");
            }

            _context.Supplies.Remove(supply);
            _context.SaveChanges();
            return NoContent();
        }
    }
}
