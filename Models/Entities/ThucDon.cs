using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class ThucDon
{
    public string MaMon { get; set; } = null!;

    public int? SoThuTu { get; set; }

    public string TenMon { get; set; } = null!;

    public decimal GiaTien { get; set; }

    public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();

    public virtual ICollection<ChiTietKhuyenMai> ChiTietKhuyenMais { get; set; } = new List<ChiTietKhuyenMai>();

    public virtual ICollection<DinhLuong> DinhLuongs { get; set; } = new List<DinhLuong>();
}
