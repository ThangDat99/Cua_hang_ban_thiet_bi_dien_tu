using Microsoft.EntityFrameworkCore;

namespace OnlineShop.Models
{
    public class ShopDBContext : DbContext
    {
        public ShopDBContext(DbContextOptions<ShopDBContext> options) : base(options) { }
        public DbSet<LoaiSanPham> LoaiSanPham { get; set; }
        public DbSet<HangSanXuat> HangSanXuat { get; set; }
        public DbSet<SanPham> SanPham { get; set; }
        public DbSet<NguoiDung> NguoiDung { get; set; }
        public DbSet<TrangThai> TrangThai { get; set; }
        public DbSet<DonHang> DonHang { get; set; }
        public DbSet<DonHang_ChiTiet> DonHang_ChiTiet { get; set; }
        public DbSet<GioHang> GioHang { get; set; }
        public DbSet<NguoiDung_DiaChi> NguoiDung_DiaChi { get; set; } = default!;
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LoaiSanPham>().ToTable("LoaiSanPham");
            modelBuilder.Entity<HangSanXuat>().ToTable("HangSanXuat");
            modelBuilder.Entity<SanPham>().ToTable("SanPham");
            modelBuilder.Entity<NguoiDung>().ToTable("NguoiDung");
            modelBuilder.Entity<TrangThai>().ToTable("TrangThai");
            modelBuilder.Entity<DonHang>().ToTable("DonHang");
            modelBuilder.Entity<DonHang_ChiTiet>().ToTable("DonHang_ChiTiet");
            modelBuilder.Entity<GioHang>().ToTable("GioHang");
        }
    }
}
