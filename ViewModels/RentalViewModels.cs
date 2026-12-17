namespace CinemaApp.ViewModels;

public class RentalHistoryItemVm
{
    public int RentalId { get; set; }
    public string MovieTitle { get; set; } = "";
    public DateTime RentedAt { get; set; }
}

public class MostRentedMovieVm
{
    public string MovieName { get; set; } = "";
    public int RentalCount { get; set; }
}