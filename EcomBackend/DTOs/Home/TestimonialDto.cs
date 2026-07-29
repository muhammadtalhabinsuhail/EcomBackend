namespace EcomBackend.DTOs.Home;

public class TestimonialDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public int Rating { get; set; }
    public string? Text { get; set; }
    public string Date { get; set; } = null!;
    public bool Verified { get; set; }
}
