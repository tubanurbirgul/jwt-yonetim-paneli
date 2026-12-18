namespace YonetimPaneli.Models.ViewModels;

public record KullaniciSatiri(Kullanici Kullanici, int AktifOturum, bool Kilitli);

public record KategoriSatiri(Kategori Kategori, int UrunSayisi, decimal StokDegeri, int KritikStok);
