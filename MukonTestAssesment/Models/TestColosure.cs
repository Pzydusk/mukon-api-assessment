namespace MukonTestAssesment.Models
{
    public class TestClosure
    {
        public Guid Id { get; set; }
        public Guid AncestorId { get; set; }
        public Guid DescendantId { get; set; }
        public int Depth { get; set; }
        public bool IsActive { get; set; }
    }
}
