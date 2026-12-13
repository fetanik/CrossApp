using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

public sealed class BookFormModel
{
    [StringLength(64, ErrorMessage = "Максимум 64 символи.")]
    public string? Id { get; set; }

    [Required(ErrorMessage = "Вкажіть ISBN.")]
    [StringLength(32, ErrorMessage = "Максимум 32 символи.")]
    public string Isbn { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть назву книги.")]
    [StringLength(300, ErrorMessage = "Максимум 300 символів.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть автора.")]
    [StringLength(200, ErrorMessage = "Максимум 200 символів.")]
    public string Author { get; set; } = "";

    [Range(1, 9999, ErrorMessage = "Рік має бути від 1 до 9999.")]
    public int Year { get; set; } = DateTime.Now.Year;

    public int Copies { get; set; } = 1;
}
