using MukonTestAssesment.Models;

namespace MukonTestAssesment.Data
{
    public static class Bootstrap
    {
        public static void Seed()
        {
            
            if (MockDB.Tests.Count > 0) return;
            AddTest("UCE", "Urea, Createnine, Electrolytes", 'G', true);
            AddTest("Electrolytes", "Electrolytes", 'G', true);
            AddTest("Na", "Sodium", 'S', true);
            AddTest("K", "Potassium", 'S', true);
            AddTest("Cl", "Chloride", 'S', true);
            AddTest("U&E", "Urea, Creatinine", 'G', true);
            AddTest("Urea", "Urea", 'S', true);
            AddTest("Creat", "Creatinine", 'S', true);
            AddTest("24hrCreat", "24 hour Createnine", 'G', true);
            AddTest("U-Creat", "Urine Createnine", 'S', true);

            var byMnemonic = MockDB.Tests.ToDictionary(t => t.Mnemonic, t => t.Id, StringComparer.OrdinalIgnoreCase);

            AddChild(byMnemonic["UCE"], byMnemonic["Electrolytes"]);
            AddChild(byMnemonic["Electrolytes"], byMnemonic["Na"]);
            AddChild(byMnemonic["Electrolytes"], byMnemonic["K"]);
            AddChild(byMnemonic["Electrolytes"], byMnemonic["Cl"]);
            AddChild(byMnemonic["UCE"], byMnemonic["U&E"]);
            AddChild(byMnemonic["U&E"], byMnemonic["Urea"]);
            AddChild(byMnemonic["U&E"], byMnemonic["Creat"]);
            AddChild(byMnemonic["24hrCreat"], byMnemonic["Creat"]);
            AddChild(byMnemonic["24hrCreat"], byMnemonic["U-Creat"]);
        }

        private static void AddTest(string mnemonic, string name, char type, bool isActive)
        {
            var test = new Test
            {
                Id = Guid.NewGuid(),
                Mnemonic = mnemonic,
                Name = name,
                Type = type,
                IsActive = isActive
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
        }

        private static void AddChild(Guid parentId, Guid childId)
        {
            var parent = MockDB.Tests.First(t => t.Id == parentId);
            var child = MockDB.Tests.First(t => t.Id == childId);
            if (!parent.IsActive || !child.IsActive) throw new InvalidOperationException("Inactive test in seed.");
            if (parent.Type == 'S') throw new InvalidOperationException("Single parent in seed.");
            bool wouldCreateCycle = MockDB.Closures.Any(c =>
                c.IsActive && c.AncestorId == childId && c.DescendantId == parentId);
            if (wouldCreateCycle) throw new InvalidOperationException("Seed would create a cycle.");
            var parentAncestors = MockDB.Closures
                .Where(c => c.DescendantId == parentId)
                .ToList();
            var childDescendants = MockDB.Closures
                .Where(c => c.AncestorId == childId)
                .ToList();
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
                        existing.IsActive = true;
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
                }
            }
        }
    }
}
