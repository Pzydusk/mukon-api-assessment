using Microsoft.AspNetCore.Mvc;
using MukonTestAssesment.Data;
using MukonTestAssesment.DTOs;
using MukonTestAssesment.Models;

namespace MukonTestAssesment.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestsController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(MockDB.Tests.Select(t => new TestDto
            {
                Id = t.Id,
                Mnemonic = t.Mnemonic,
                Name = t.Name,
                Type = t.Type,
                IsActive = t.IsActive
            }));
        }

        [HttpPost]
        public IActionResult Create([FromBody] TestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Mnemonic) ||
                string.IsNullOrWhiteSpace(dto.Name) ||
                (dto.Type != 'G' && dto.Type != 'S'))
                return BadRequest("Mnemonic, Name, and Type ('G' or 'S') are required.");

            if (MockDB.Tests.Any(t => t.Mnemonic.Equals(dto.Mnemonic, StringComparison.OrdinalIgnoreCase)))
                return Conflict("Mnemonic must be unique.");

            var test = new Test
            {
                Id = Guid.NewGuid(),
                Mnemonic = dto.Mnemonic,
                Name = dto.Name,
                Type = dto.Type,
                IsActive = dto.IsActive
            };

            MockDB.Tests.Add(test);

            MockDB.Closures.Add(new TestClosure
            {
                Id = Guid.NewGuid(),
                AncestorId = test.Id,
                DescendantId = test.Id,
                Depth = 0,
                IsActive = true
            });

            dto.Id = test.Id;
            return Ok(dto);
        }

        [HttpPost("children/{parentId}/{childId}")]
        public IActionResult AddChild([FromRoute] Guid parentId, [FromRoute] Guid childId)
        {
            var parent = MockDB.Tests.FirstOrDefault(t => t.Id == parentId);
            var child = MockDB.Tests.FirstOrDefault(t => t.Id == childId);

            if (parent is null || child is null)
                return NotFound("Parent or child test not found.");

            if (!parent.IsActive || !child.IsActive)
                return BadRequest("Inactive tests cannot be added to a hierarchy.");

            if (parent.Type == 'S')
                return BadRequest("Single tests may not have children.");

            if (child.Type == 'S')
            {
                bool childHasChildren = MockDB.Closures.Any(c => c.IsActive && c.AncestorId == childId && c.Depth == 1);
                if (childHasChildren)
                    return BadRequest("Cannot add: child is a single test but already has children.");
            }

            bool wouldCreateCycle = MockDB.Closures.Any(c =>
                c.IsActive &&
                c.AncestorId == childId &&
                c.DescendantId == parentId
            );
            if (wouldCreateCycle)
                return BadRequest("Cannot add child: would create a cycle (parent would become a descendant of itself).");

            var parentAncestors = MockDB.Closures
                .Where(c => c.DescendantId == parentId)
                .ToList();

            var childDescendants = MockDB.Closures
                .Where(c => c.AncestorId == childId)
                .ToList();

            if (!parentAncestors.Any() || !childDescendants.Any())
                return Problem("Closure table missing required self rows (depth 0). Ensure every test has a depth 0 closure.");

            int created = 0;
            foreach (var a in parentAncestors)
            {
                foreach (var d in childDescendants)
                {
                    var ancestorId = a.AncestorId;
                    var descendantId = d.DescendantId;
                    var depth = a.Depth + 1 + d.Depth;

                    var existing = MockDB.Closures.FirstOrDefault(x =>
                        x.AncestorId == ancestorId &&
                        x.DescendantId == descendantId &&
                        x.Depth == depth
                    );

                    if (existing is not null)
                    {
                        if (!existing.IsActive)
                        {
                            existing.IsActive = true;
                        }
                        continue;
                    }

                    MockDB.Closures.Add(new TestClosure
                    {
                        Id = Guid.NewGuid(),
                        AncestorId = ancestorId,
                        DescendantId = descendantId,
                        Depth = depth,
                        IsActive = true
                    });
                    created++;
                }
            }

            return Ok(new { message = "Child relationship added.", createdClosures = created });
        }

        public record TestNode(Guid Id, string Mnemonic, string Name, char Type, bool IsActive, List<TestNode> Children);

        [HttpGet("tree/{id}")]
        public IActionResult GetTree([FromRoute] Guid id)
        {
            var root = MockDB.Tests.FirstOrDefault(t => t.Id == id);
            if (root is null) return NotFound();

            var activeEdges = MockDB.Closures
                .Where(c => c.IsActive && c.Depth == 1)
                .ToList();

            var childrenByParent = activeEdges
                .GroupBy(e => e.AncestorId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.DescendantId).ToList());

            var visited = new HashSet<Guid>();
            TestNode Build(Guid testId)
            {
                if (!visited.Add(testId))
                    return new TestNode(testId, "CYCLE", "Cycle detected", 'G', false, new());

                var t = MockDB.Tests.First(x => x.Id == testId);

                var childIds = childrenByParent.TryGetValue(testId, out var list) ? list : new List<Guid>();
                var childNodes = childIds.Select(Build).ToList();

                visited.Remove(testId);

                return new TestNode(t.Id, t.Mnemonic, t.Name, t.Type, t.IsActive, childNodes);
            }

            return Ok(Build(id));
        }

        [HttpPatch("children/toggle/{parentId}/{childId}")]
        public IActionResult ToggleChildRelationship([FromRoute] Guid parentId, [FromRoute] Guid childId)
        {
            var edge = MockDB.Closures.FirstOrDefault(c =>
                c.AncestorId == parentId &&
                c.DescendantId == childId &&
                c.Depth == 1
            );

            if (edge is null)
                return NotFound("There is no direct parent-child relationship between these two tests.");

            edge.IsActive = !edge.IsActive;

            return Ok(new { message = "Relationship toggled.", isActive = edge.IsActive, closureId = edge.Id });
        }


        [HttpDelete("children/{parentId}/{childId}")]
        public IActionResult RemoveChildRelationship([FromRoute] Guid parentId, [FromRoute] Guid childId)
        {
            var directEdge = MockDB.Closures.FirstOrDefault(c =>
                c.AncestorId == parentId &&
                c.DescendantId == childId &&
                c.Depth == 1
            );

            if (directEdge is null)
                return NotFound("No direct child relationship exists between the given parent and child tests.");
            
            var parentAncestors = MockDB.Closures
                .Where(c => c.DescendantId == parentId)
                .Select(c => new { c.AncestorId, c.Depth })
                .ToList();
            
            var childDescendants = MockDB.Closures
                .Where(c => c.AncestorId == childId)
                .Select(c => new { c.DescendantId, c.Depth })
                .ToList();

            var toRemove = new List<TestClosure>();

            foreach (var a in parentAncestors)
            {
                foreach (var d in childDescendants)
                {
                    int expectedDepth = a.Depth + 1 + d.Depth;

                    var matches = MockDB.Closures.Where(x =>
                        x.AncestorId == a.AncestorId &&
                        x.DescendantId == d.DescendantId &&
                        x.Depth == expectedDepth
                    );

                    toRemove.AddRange(matches);
                }
            }

            var distinct = toRemove
                .GroupBy(x => x.Id)
                .Select(g => g.First())
                .ToList();
            
            foreach (var c in distinct)
                MockDB.Closures.Remove(c);

            return Ok(new { message = "Child relationship removed (hard delete).", removed = distinct.Count });
        }

        [HttpPut("{id}")]
        public IActionResult Update([FromRoute] Guid id, [FromBody] TestDto dto)
        {
            var existing = MockDB.Tests.FirstOrDefault(t => t.Id == id);
            if (existing is null) return NotFound();

            if (string.IsNullOrWhiteSpace(dto.Mnemonic) ||
                string.IsNullOrWhiteSpace(dto.Name) ||
                (dto.Type != 'G' && dto.Type != 'S'))
                return BadRequest("Mnemonic, Name, and Type ('G' or 'S') are required.");

            bool mnemonicTaken = MockDB.Tests.Any(t =>
                t.Id != id &&
                t.Mnemonic.Equals(dto.Mnemonic, StringComparison.OrdinalIgnoreCase));

            if (mnemonicTaken)
                return Conflict("Mnemonic must be unique.");

            if (existing.Type == 'G' && dto.Type == 'S')
            {
                bool hasActiveChildren = MockDB.Closures.Any(c =>
                    c.IsActive && c.AncestorId == id && c.Depth == 1);

                if (hasActiveChildren)
                    return BadRequest("Cannot change Group to Single while it has active child relationships.");
            }

            existing.Mnemonic = dto.Mnemonic;
            existing.Name = dto.Name;
            existing.Type = dto.Type;
            existing.IsActive = dto.IsActive;

            dto.Id = id;
            return Ok(dto);
        }

        [HttpDelete("{id}")]
        public IActionResult Delete([FromRoute] Guid id)
        {
            var test = MockDB.Tests.FirstOrDefault(t => t.Id == id);
            if (test is null)
                return NotFound("Test not found.");

            bool hasActiveChildren = MockDB.Closures.Any(c =>
                c.IsActive &&
                c.AncestorId == id &&
                c.Depth == 1
            );

            if (hasActiveChildren)
                return BadRequest("Deletion not allowed: Test has active child relationships.");

            MockDB.Tests.Remove(test);

            var closuresToRemove = MockDB.Closures
                .Where(c => c.AncestorId == id || c.DescendantId == id)
                .ToList();

            foreach (var c in closuresToRemove)
                MockDB.Closures.Remove(c);

            return Ok(new { message = "Test deleted.", removedClosures = closuresToRemove.Count });
        }

        [HttpGet("byMnemonic/tree/{mnemonic}")]
        public IActionResult GetTreeByMnemonic([FromRoute] string mnemonic)
        {
            var test = MockDB.Tests.FirstOrDefault(t =>
                t.Mnemonic.Equals(mnemonic, StringComparison.OrdinalIgnoreCase));

            if (test is null) return NotFound("Test not found.");

            return GetTree(test.Id);
        }
    }
}
