using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class NguyenLieu
{
    public string MaNguyenLieu { get; set; } = null!;

    public string TenThanhPhan { get; set; } = null!;

    public string DonViTinh { get; set; } = null!;

    public decimal? KhoiLuongTon { get; set; }

    public virtual ICollection<ChiTietXuatNhapHang> ChiTietXuatNhapHangs { get; set; } = new List<ChiTietXuatNhapHang>();

    public virtual ICollection<DinhLuong> DinhLuongs { get; set; } = new List<DinhLuong>();
}
