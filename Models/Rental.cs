namespace CinemaApp.Models;

public class Rental
{
    public int Id { get; set; }
    public int MovieId { get; set; }   // logical reference to Movie (other database): no navigation
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime RentedAt { get; set; }
}