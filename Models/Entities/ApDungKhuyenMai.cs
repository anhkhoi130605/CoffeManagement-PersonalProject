using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class ApDungKhuyenMai
{
    public int MaApDung { get; set; }

    public string MaDonHang { get; set; } = null!;

    public string MaMon { get; set; } = null!;

    public string MaChiTietKm { get; set; } = null!;

    public virtual ChiTietDonHang ChiTietDonHang { get; set; } = null!;

    public virtual ChiTietKhuyenMai MaChiTietKmNavigation { get; set; } = null!;
}
