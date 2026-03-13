using Microsoft.EntityFrameworkCore;
using LetterboxdClone.Models;

namespace LetterboxdClone.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<UsersData> Users { get; set; }
        public DbSet<UserMdata> WatchedMovies { get; set; }
        public DbSet<UserWdata> Watchlist { get; set; }
        public DbSet<MovieRating> MovieRatings { get; set; }
        public DbSet<MovieList> MovieLists { get; set; }
        public DbSet<MovieListItem> MovieListItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure relationships and constraints
            modelBuilder.Entity<UserMdata>()
                .HasOne(u => u.User)
                .WithMany(u => u.WatchedMovies)
                .HasForeignKey(u => u.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<UserWdata>()
                .HasOne(u => u.User)
                .WithMany(u => u.Watchlist)
                .HasForeignKey(u => u.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MovieRating>()
                .HasOne(m => m.User)
                .WithMany(u => u.Ratings)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MovieList>()
                .HasOne(m => m.User)
                .WithMany(u => u.Lists)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MovieListItem>()
                .HasOne(m => m.MovieList)
                .WithMany(l => l.Items)
                .HasForeignKey(m => m.MovieListId)
                .OnDelete(DeleteBehavior.Cascade);

            // Add indexes for better performance
            modelBuilder.Entity<UserMdata>()
                .HasIndex(u => new { u.UserId, u.MovieId });

            modelBuilder.Entity<UserMdata>()
                .HasIndex(u => u.WatchedAt);

            modelBuilder.Entity<UserWdata>()
                .HasIndex(u => u.UserId);

            modelBuilder.Entity<MovieRating>()
                .HasIndex(m => m.TmdbId);
        }
    }
}