using System.ComponentModel.DataAnnotations;
using System.ComponentModel;

namespace OnlineShop.Models
{
    public class HangSanXuat
    {
        [DisplayName("Mã HSX")]
        public int ID { get; set; }

        [StringLength(255)]
        [Required(ErrorMessage = "Tên hãng sản xuất không được bỏ trống.")]
        [DisplayName("Tên hãng sản xuất")]
        public required string TenHangSanXuat { get; set; }

        [StringLength(255)]
        [DisplayName("Tên hãng sản xuất không dấu")]
        public string? TenHangSanXuatKhongDau { get; set; }
        public ICollection<SanPham>? SanPham { get; set; }
    }
}
