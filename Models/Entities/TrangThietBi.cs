using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CoffeManagement.Models.Entities;

public partial class TrangThietBi
{
    public string MaThietBi { get; set; } = null!;

    public string TenThietBi { get; set; } = null!;

    public DateOnly? NgayMua { get; set; }

    public int? SoLuong { get; set; }

    public decimal? DonGia { get; set; }

    public decimal? Gia { get; set; }

    public Guid? MaNhanVien { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public virtual NhanVien? MaNhanVienNavigation { get; set; }
}
