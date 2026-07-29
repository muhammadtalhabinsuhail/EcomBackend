using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public int UserId { get; set; }

    public short Rating { get; set; }

    public string? Title { get; set; }

    public string? Comment { get; set; }

    public int HelpfulCount { get; set; }

    public bool IsVerified { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Product Product { get; set; } = null!;

    public virtual ICollection<ReviewHelpfulVote> ReviewHelpfulVotes { get; set; } = new List<ReviewHelpfulVote>();

    public virtual User User { get; set; } = null!;
}
