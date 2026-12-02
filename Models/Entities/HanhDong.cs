using System;
using System.Collections.Generic;

namespace CoffeManagement.Models.Entities;

public partial class HanhDong
{
    public string MaHanhDong { get; set; } = null!;

    public string TenHanhDong { get; set; } = null!;

    public string? MoTa { get; set; }

    public virtual ICollection<LichSuThaoTacBan> LichSuThaoTacBans { get; set; } = new List<LichSuThaoTacBan>();
}
