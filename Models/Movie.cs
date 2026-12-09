using System.ComponentModel.DataAnnotations;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2,
        ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Veuillez choisir un genre.")]
    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }

    public bool IsAvailable { get; set; } = true;

    [Timestamp]                       // optimistic concurrency token (used in Step 6)
    public byte[]? RowVersion { get; set; }
}