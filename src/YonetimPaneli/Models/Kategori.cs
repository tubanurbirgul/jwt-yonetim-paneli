using System.ComponentModel.DataAnnotations;

namespace YonetimPaneli.Models;

public class Kategori
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kategori adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Kategori adı en fazla 50 karakter olabilir.")]
    [Display(Name = "Kategori Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    // Bir kategoride birden çok ürün olabilir (1-N ilişki)
    public ICollection<Urun> Urunler { get; set; } = new List<Urun>();
}
