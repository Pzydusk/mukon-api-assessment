namespace MukonTestAssesment.DTOs
{
    public class TestDto
    {
        public Guid? Id { get; set; }
        public string Mnemonic { get; set; } = null!;
        public string Name { get; set; } = null!;
        public char Type { get; set; }
        public bool IsActive { get; set; }
    }
}
