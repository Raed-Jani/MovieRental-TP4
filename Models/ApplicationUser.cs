using Microsoft.AspNetCore.Identity;

namespace CinemaApp.Models;

public class ApplicationUser : IdentityUser
{
    public string? City { get; set; }

    // Référence LOGIQUE vers Customer (autre base) : pas de clé étrangère possible.
    public int? CustomerId { get; set; }
}