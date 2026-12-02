using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class LichSuThaoTacBan
{
    public int MaLichSu { get; set; }

    public string MaHanhDong { get; set; } = null!;

    public string? MaBanCu { get; set; }

    public string? MaBanMoi { get; set; }

    public Guid? MaNhanVien { get; set; }

    public DateTime? ThoiGian { get; set; }

    public virtual Ban? MaBanCuNavigation { get; set; }

    public virtual Ban? MaBanMoiNavigation { get; set; }

    public virtual HanhDong MaHanhDongNavigation { get; set; } = null!;

    public virtual NhanVien? MaNhanVienNavigation { get; set; }
}
