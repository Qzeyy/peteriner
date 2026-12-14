using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

// Randevu alma ve düzenleme formunun alanları.
// VeterinerId ve Baslangic, kullanıcı boş saatlerden birine tıklayınca jQuery ile doldurulur.
public class RandevuFormViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih seçiniz.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Boş saatlerden birini seçiniz.")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Boş saatlerden birini seçiniz.")]
    public DateTime? Baslangic { get; set; }
}
