using Microsoft.AspNetCore.Mvc;
using MukonTestAssesment.Data;
using MukonTestAssesment.DTOs;
using MukonTestAssesment.Models;

namespace MukonTestAssesment.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestClosuresController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetAll()
        {
            var result = MockDB.Closures.Select(c => new TestClosureDto
            {
                Id = c.Id,
                AncestorId = c.AncestorId,
                DescendantId = c.DescendantId,
                Depth = c.Depth,
                IsActive = c.IsActive
            });

            return Ok(result);
        }

        [HttpGet("{id}")]
        public IActionResult GetById([FromRoute] Guid id)
        {
            var closure = MockDB.Closures.FirstOrDefault(c => c.Id == id);
            if (closure is null) return NotFound("TestClosure not found.");
            return Ok(new TestClosureDto
            {
                Id = closure.Id,
                AncestorId = closure.AncestorId,
                DescendantId = closure.DescendantId,
                Depth = closure.Depth,
                IsActive = closure.IsActive
            });
        }

        [HttpPost]
        public IActionResult Create([FromBody] TestClosureDto dto)
        {
            if (dto.AncestorId == Guid.Empty || dto.DescendantId == Guid.Empty)
                return BadRequest("AncestorId and DescendantId are required.");

            if (dto.Depth < 0)
                return BadRequest("Depth must be >= 0.");

            if (dto.Depth == 0 && dto.AncestorId != dto.DescendantId)
                return BadRequest("For depth 0, the ancestor and descendant must be the same test (a test must reference itself at depth 0).");

            var closure = new TestClosure
            {
                Id = Guid.NewGuid(),
                AncestorId = dto.AncestorId,
                DescendantId = dto.DescendantId,
                Depth = dto.Depth,
                IsActive = dto.IsActive
            };

            MockDB.Closures.Add(closure);

            dto.Id = closure.Id;
            return Ok(dto);
        }

        [HttpPatch("toggle/{id}")]
        public IActionResult Toggle([FromRoute] Guid id)
        {
            var closure = MockDB.Closures.FirstOrDefault(c => c.Id == id);
            if (closure is null) return NotFound("TestClosure not found.");

            if (closure.Depth == 0 && closure.AncestorId == closure.DescendantId)
                return BadRequest("Cannot toggle the depth 0 self-closure row.");

            closure.IsActive = !closure.IsActive;

            return Ok(new { message = "TestClosure toggled.", id = closure.Id, isActive = closure.IsActive });
        }

        [HttpDelete("{id}")]
        public IActionResult Delete([FromRoute] Guid id)
        {
            var closure = MockDB.Closures.FirstOrDefault(c => c.Id == id);
            if (closure is null) return NotFound("TestClosure not found.");

            if (closure.Depth == 0 && closure.AncestorId == closure.DescendantId)
                return BadRequest("Cannot delete the required depth 0 self-closure row.");

            MockDB.Closures.Remove(closure);

            return Ok(new { message = "TestClosure deleted.", id });
        }
    }
}
