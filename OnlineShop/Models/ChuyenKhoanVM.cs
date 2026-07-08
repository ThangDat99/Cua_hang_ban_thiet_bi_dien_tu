namespace OnlineShop.Models
{
    public class ChuyenKhoanVM
    {
        public DonHang DonHang { get; set; } = default!;
        public long Amount { get; set; }
        public string AddInfo { get; set; } = "";
        public string? QrDataUrl { get; set; }
    }
}
