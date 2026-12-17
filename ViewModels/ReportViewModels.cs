namespace CinemaApp.ViewModels;

public class MovieListItemVm
{
    public string Name { get; set; } = "";
    public string GenreName { get; set; } = "";
    public bool IsAvailable { get; set; }
}

public class GenreCountVm
{
    public string GenreName { get; set; } = "";
    public int MovieCount { get; set; }
}