using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    // Довжини збігаються з обмеженнями API (BookLimits), але Core і Infrastructure їх не ділять через посилання.
    private const int IdMaxLength = 64;
    private const int IsbnMaxLength = 32;
    private const int TitleMaxLength = 300;
    private const int AuthorMaxLength = 200;
    private const int ReaderIdMaxLength = 64;
    private const int StatusMaxLength = 32;

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<BookRow> Books => Set<BookRow>();

    public DbSet<BookCopyRow> Copies => Set<BookCopyRow>();

    public DbSet<LoanRow> Loans => Set<LoanRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BookRow>(book =>
        {
            book.ToTable("Books");
            book.HasKey(row => row.Id);
            book.Property(row => row.Id).HasMaxLength(IdMaxLength).IsRequired();
            book.Property(row => row.Isbn).HasMaxLength(IsbnMaxLength).IsRequired();
            book.Property(row => row.Title).HasMaxLength(TitleMaxLength).IsRequired();
            book.Property(row => row.Author).HasMaxLength(AuthorMaxLength);
            book.Property(row => row.Year).IsRequired();
            book.HasIndex(row => row.Isbn).IsUnique();

            book.HasMany(row => row.Copies)
                .WithOne(copy => copy.Book)
                .HasForeignKey(copy => copy.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookCopyRow>(copy =>
        {
            copy.ToTable("Copies");
            copy.HasKey(row => row.Id);
            copy.Property(row => row.Id).HasMaxLength(IdMaxLength).IsRequired();
            copy.Property(row => row.BookId).HasMaxLength(IdMaxLength).IsRequired();
            copy.Property(row => row.IsIssued).IsRequired();
        });

        modelBuilder.Entity<LoanRow>(loan =>
        {
            loan.ToTable("Loans");
            loan.HasKey(row => row.Id);
            loan.Property(row => row.Id).HasMaxLength(IdMaxLength).IsRequired();
            loan.Property(row => row.BookCopyId).HasMaxLength(IdMaxLength).IsRequired();
            loan.Property(row => row.ReaderId).HasMaxLength(ReaderIdMaxLength).IsRequired();
            loan.Property(row => row.Status).HasMaxLength(StatusMaxLength).IsRequired();
            loan.Property(row => row.IssuedOn).IsRequired();
        });
    }
}
