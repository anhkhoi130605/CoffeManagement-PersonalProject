using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.Models.Entities;

public partial class Marketing
{
    public string MaKhuyenMai { get; set; } = null!;

    public string TenKhuyenMai { get; set; } = null!;

    public DateOnly NgayBatDau { get; set; }

    public DateOnly NgayKetThuc { get; set; }

    public decimal? GiamGia { get; set; }

    public Guid? MaNhanVien { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public virtual ICollection<ChiTietKhuyenMai> ChiTietKhuyenMais { get; set; } = new List<ChiTietKhuyenMai>();

    public virtual NhanVien? MaNhanVienNavigation { get; set; }
}
