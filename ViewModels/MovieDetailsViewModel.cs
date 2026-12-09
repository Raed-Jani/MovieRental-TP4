using Microsoft.AspNetCore.Mvc.Rendering;
using CinemaApp.ViewModels;
namespace CinemaApp.ViewModels 
{
    public class MovieDetailsViewModel
    {
        public Movie Movie { get; set; } = null!;
        public List<Review> Reviews { get; set; } = new();
        public double AverageRating { get; set; }
        public SelectList? Customers { get; set; }
        public Review NewReview { get; set; } = new();
    }
}