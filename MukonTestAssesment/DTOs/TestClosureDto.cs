namespace MukonTestAssesment.DTOs
{
    public class TestClosureDto
    {
        public Guid? Id { get; set; }
        public Guid AncestorId { get; set; }
        public Guid DescendantId { get; set; }
        public int Depth { get; set; }
        public bool IsActive { get; set; }
    }
}
