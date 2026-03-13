using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LetterboxdClone.Models
{
    public class UsersData
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(128)]
        public string Password { get; set; } = string.Empty;

        [StringLength(255)]
        public string Pfp { get; set; } = "assets/pfp/default.jpeg";

        // Navigation properties
        public ICollection<UserMdata> WatchedMovies { get; set; } = new List<UserMdata>();
        public ICollection<UserWdata> Watchlist { get; set; } = new List<UserWdata>();
        public ICollection<MovieList> Lists { get; set; } = new List<MovieList>();
        public ICollection<MovieRating> Ratings { get; set; } = new List<MovieRating>();

        // Methods matching Django model
        public void SetPassword(string rawPassword)
        {
            Password = BCrypt.Net.BCrypt.HashPassword(rawPassword);
        }

        public bool CheckPassword(string rawPassword)
        {
            return BCrypt.Net.BCrypt.Verify(rawPassword, Password);
        }
    }
}