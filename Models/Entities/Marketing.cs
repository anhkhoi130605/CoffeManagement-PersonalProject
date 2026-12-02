using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class Marketing
{
    public string MaKhuyenMai { get; set; } = null!;

    public string TenKhuyenMai { get; set; } = null!;

    public DateOnly NgayBatDau { get; set; }

    public DateOnly NgayKetThuc { get; set; }

    public decimal? GiamGia { get; set; }

    public Guid? MaNhanVien { get; set; }

    public virtual ICollection<ChiTietKhuyenMai> ChiTietKhuyenMais { get; set; } = new List<ChiTietKhuyenMai>();

    public virtual NhanVien? MaNhanVienNavigation { get; set; }
}
