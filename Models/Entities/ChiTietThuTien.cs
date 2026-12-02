using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class ChiTietThuTien
{
    public int MaThuTien { get; set; }

    public string MaDonHang { get; set; } = null!;

    public int? MaGiaoDich { get; set; }

    public decimal SoTienThu { get; set; }

    public DateTime? NgayThu { get; set; }

    public virtual DonHang MaDonHangNavigation { get; set; } = null!;

    public virtual NganSach? MaGiaoDichNavigation { get; set; }
}
