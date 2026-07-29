namespace EcomBackend.DTOs.Products;

public class ReviewDto
{
    public int Id { get; set; }
    public string User { get; set; } = null!;
    public string Avatar { get; set; } = null!;
    public int Rating { get; set; }
    public string Date { get; set; } = null!;
    public string? Title { get; set; }
    public string? Comment { get; set; }
    public int Helpful { get; set; }
    public bool Verified { get; set; }
}
