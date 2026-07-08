using System.ComponentModel.DataAnnotations;
using System.ComponentModel;

namespace OnlineShop.Models
{
    public class NguoiDung_DiaChi
    {
        public int ID { get; set; }

        [Required]
        public int NguoiDungID { get; set; }

        [DisplayName("Họ và tên")]
        [Required, StringLength(255)]
        public string HoTen { get; set; } = default!;

        [DisplayName("Điện thoại")]
        [Required, StringLength(20)]
        public string DienThoai { get; set; } = default!;

        [DisplayName("Địa chỉ chi tiết")]
        [Required, StringLength(500)]
        public string DiaChiChiTiet { get; set; } = default!;

        [DisplayName("Tỉnh/TP")]
        [StringLength(100)]
        public string? Tinh { get; set; }

        [DisplayName("Quận/Huyện")]
        [StringLength(100)]
        public string? Quan { get; set; }

        [DisplayName("Phường/Xã")]
        [StringLength(100)]
        public string? Phuong { get; set; }

        [DisplayName("Đặt mặc định")]
        public bool MacDinh { get; set; }

        public NguoiDung? NguoiDung { get; set; }
    }
}
