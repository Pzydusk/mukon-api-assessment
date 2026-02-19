using MukonTestAssesment.Models;

namespace MukonTestAssesment.Data
{
    public static class MockDB
    {
        public static List<Test> Tests { get; } = new();
        public static List<TestClosure> Closures { get; } = new();
        public static Test? GetTest(Guid id)
        {
            return Tests.FirstOrDefault(t => t.Id == id);
        }

        public static IEnumerable<TestClosure> ActiveClosures()
        {
            return Closures.Where(c => c.IsActive);
        }
    }
}
