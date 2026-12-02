using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class ChiTietChiTien
{
    public int MaChiTien { get; set; }

    public DateOnly NgayChi { get; set; }

    public string KhoanChi { get; set; } = null!;

    public decimal SoTien { get; set; }

    public Guid MaNhanVien { get; set; }

    public int? MaGiaoDich { get; set; }

    public virtual NganSach? MaGiaoDichNavigation { get; set; }

    public virtual NhanVien MaNhanVienNavigation { get; set; } = null!;
}
