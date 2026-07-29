using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class HeroSlide
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string? Subtitle { get; set; }

    public string? Badge { get; set; }

    public string CtaText { get; set; } = null!;

    public string CtaLink { get; set; } = null!;

    public string? BgClasses { get; set; }

    public short SortOrder { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
