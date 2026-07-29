using System.ComponentModel.DataAnnotations;

namespace EcomBackend.DTOs.Home;

public class NewsletterSubscribeDto
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address")]
    public string Email { get; set; } = null!;
}
