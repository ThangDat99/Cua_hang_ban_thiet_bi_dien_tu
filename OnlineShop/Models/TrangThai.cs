using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace OnlineShop.Models
{
    public class TrangThai
    {
        [DisplayName("Mã TT")]
        public int ID { get; set; }

        [StringLength(255)]
        [Required(ErrorMessage = "Tên trạng thái không được bỏ trống.")]
        [DisplayName("Tên trạng thái")]
        public required string MoTa { get; set; }

        [StringLength(255)]
        [DisplayName("Tên tình trạng không dấu")]
        public string? MoTaKhongDau { get; set; }
        public ICollection<DonHang>? DonHang { get; set; }
    }
}
