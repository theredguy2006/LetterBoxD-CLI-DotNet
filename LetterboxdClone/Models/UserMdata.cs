using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LetterboxdClone.Models
{
    public class UserMdata
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public UsersData User { get; set; } = null!;

        [Required]
        public int MovieId { get; set; }  // TMDB movie id

        [Required]
        [Range(1, 10)]
        public int Rating { get; set; }  // 1-10

        public DateTime WatchedAt { get; set; } = DateTime.UtcNow;
    }
}