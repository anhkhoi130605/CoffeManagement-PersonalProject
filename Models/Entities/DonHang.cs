using CoffeManagement.Models.Entities.Enum;
using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class DonHang
{
    public string MaDonHang { get; set; } = null!;

    public DateTime? NgayTao { get; set; }

    public string? MaBan { get; set; }

    public Guid? MaNhanVien { get; set; }

    public decimal? TongTien { get; set; }

    public OrderEnum TrangThai { get; set; }

    public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();

    public virtual ICollection<ChiTietThuTien> ChiTietThuTiens { get; set; } = new List<ChiTietThuTien>();

    public virtual Ban? MaBanNavigation { get; set; }

    public virtual NhanVien? MaNhanVienNavigation { get; set; }
}
