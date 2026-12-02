using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class NganSach
{
    public int MaGiaoDich { get; set; }

    public DateOnly? Ngay { get; set; }

    public string? Loai { get; set; }

    public string? KhoanMuc { get; set; }

    public int? MaHanhDongThuChi { get; set; }

    public virtual ICollection<ChiTietChiTien> ChiTietChiTiens { get; set; } = new List<ChiTietChiTien>();

    public virtual ICollection<ChiTietThuTien> ChiTietThuTiens { get; set; } = new List<ChiTietThuTien>();

    public virtual HanhDongThuChi? MaHanhDongThuChiNavigation { get; set; }
}
