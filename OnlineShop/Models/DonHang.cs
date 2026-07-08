using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace OnlineShop.Models
{
    public class DonHang
    {
        [DisplayName("Mã ĐH")]
        public int ID { get; set; }

        [DisplayName("Khách hàng")]
        [Required(ErrorMessage = "Khách hàng không được bỏ trống.")]
        public int NguoiDungID { get; set; }

        [DisplayName("Trạng thái")]
        [Required(ErrorMessage = "Trạng thái không được bỏ trống.")]
        public int TrangThaiID { get; set; }

        [StringLength(20)]
        [DisplayName("Điện thoại giao hàng")]
        [Required(ErrorMessage = "Điện thoại giao hàng không được bỏ trống.")]
        public string DienThoaiGiaoHang { get; set; }

        [StringLength(255)]
        [DisplayName("Địa chỉ giao hàng")]
        [Required(ErrorMessage = "Địa chỉ giao hàng không được bỏ trống.")]
        public string DiaChiGiaoHang { get; set; }

        [DisplayName("Ngày đặt hàng")]
        [Required(ErrorMessage = "Ngày đặt hàng không được bỏ trống.")]
        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = false)]
        public DateTime NgayDatHang { get; set; }

        [DisplayName("Phương thức thanh toán")]
        [Required]
        public PhuongThucThanhToan PhuongThucThanhToan { get; set; } = PhuongThucThanhToan.COD;

        public NguoiDung? NguoiDung { get; set; }

        [ForeignKey(nameof(TrangThaiID))]
        public TrangThai? TrangThai { get; set; }
        public ICollection<DonHang_ChiTiet>? DonHang_ChiTiet { get; set; }       
    }

    [NotMapped]
    public class DoanhThuPoint
    {
        public string Nhan { get; set; } = "";
        public decimal DoanhThu { get; set; }
        public int SoDon { get; set; }
    }

    public class ThongKeDoanhThuVM
    {
        public DateTime TuNgay { get; set; }
        public DateTime DenNgay { get; set; }
        public string CheDoGop { get; set; } = "day";

        public int? SelectedLoaiId { get; set; }     
        public List<SelectListItem> LoaiOptions { get; set; } = new();

        public decimal TongDoanhThu { get; set; }
        public int TongSoDon { get; set; }
        public decimal DoanhThuTB_MoiDon { get; set; }
        public List<DoanhThuPoint> Chuoi { get; set; } = new();
    }
}
