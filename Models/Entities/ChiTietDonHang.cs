using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class ChiTietDonHang
{
    public string MaDonHang { get; set; } = null!;

    public string MaMon { get; set; } = null!;

    public int SoLuong { get; set; }

    public decimal DonGia { get; set; }

    public virtual ICollection<ApDungKhuyenMai> ApDungKhuyenMais { get; set; } = new List<ApDungKhuyenMai>();

    public virtual DonHang MaDonHangNavigation { get; set; } = null!;

    public virtual ThucDon MaMonNavigation { get; set; } = null!;
}
