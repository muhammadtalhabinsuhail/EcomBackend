using System;
using System.Collections.Generic;

namespace EcomBackend.Models;

public partial class ProductSpecification
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public string SpecKey { get; set; } = null!;

    public string SpecValue { get; set; } = null!;

    public short SortOrder { get; set; }

    public virtual Product Product { get; set; } = null!;
}
