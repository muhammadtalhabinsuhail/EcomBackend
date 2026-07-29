using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class ReviewHelpfulVote
{
    public int Id { get; set; }

    public int ReviewId { get; set; }

    public int UserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Review Review { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
