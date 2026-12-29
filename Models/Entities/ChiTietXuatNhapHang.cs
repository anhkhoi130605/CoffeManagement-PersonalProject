using CoffeManagement.Models.Entities.Enum;
using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class ChiTietXuatNhapHang
{
    public int MaXuatNhap { get; set; }

    public string? MaNguyenLieu { get; set; }

    public Guid? MaNhanVien { get; set; }

    public InventoryActionEnum? Loai { get; set; }

    public decimal? SoLuong { get; set; }

    public DateTime? NgayNhap { get; set; }

    public DateTime? NgayXuat { get; set; }

    public decimal? DonGia { get; set; }

    public virtual NguyenLieu? MaNguyenLieuNavigation { get; set; }

    public virtual NhanVien? MaNhanVienNavigation { get; set; }
}
