using System.ComponentModel.DataAnnotations;

namespace YonetimPaneli.Models;

public class Urun
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ürün adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Ürün Adı")]
    public string Ad { get; set; } = string.Empty;

    [Range(0, 1000000, ErrorMessage = "Fiyat 0 ile 1.000.000 arasında olmalıdır.")]
    [Display(Name = "Fiyat (₺)")]
    public decimal Fiyat { get; set; }

    [Range(0, 100000, ErrorMessage = "Stok 0 veya daha büyük olmalıdır.")]
    [Display(Name = "Stok")]
    public int Stok { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir kategori seçin.")]
    [Display(Name = "Kategori")]
    public int KategoriId { get; set; }

    public Kategori? Kategori { get; set; }

    [Display(Name = "Eklenme Tarihi")]
    public DateTime EklenmeTarihi { get; set; } = DateTime.Now;
}
