namespace EcomBackend.DTOs.Home;

public class HeroSlideDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? Subtitle { get; set; }
    public string? Badge { get; set; }
    public string CtaText { get; set; } = null!;
    public string CtaLink { get; set; } = null!;
    public string? BgClasses { get; set; }
}
