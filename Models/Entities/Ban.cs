using CoffeManagement.Models.Entities.Enum;
using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class Ban
{
    public string MaBan { get; set; } = null!;

    public string? TenBan { get; set; }

    public TableEnum TrangThaiBan { get; set; }

    public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();

    public virtual ICollection<LichSuThaoTacBan> LichSuThaoTacBanMaBanCuNavigations { get; set; } = new List<LichSuThaoTacBan>();

    public virtual ICollection<LichSuThaoTacBan> LichSuThaoTacBanMaBanMoiNavigations { get; set; } = new List<LichSuThaoTacBan>();

    public virtual ICollection<ThongTinDatBan> ThongTinDatBans { get; set; } = new List<ThongTinDatBan>();
}
